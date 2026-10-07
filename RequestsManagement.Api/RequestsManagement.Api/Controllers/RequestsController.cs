using Microsoft.AspNetCore.Mvc;
using RequestsManagement.Core.DTOs; // namespace המעודכן של ה-DTOs ב-Core
using RequestsManagement.Infrastructure.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace RequestsManagement.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RequestsController : ControllerBase
    {
        private readonly IRequestService _requestService;

        // הזרקת ממשק השירות (Dependency Injection) במקום ה-DbContext
        public RequestsController(IRequestService requestService)
        {
            _requestService = requestService;
        }

        /// <summary>
        /// שליפת פניות עם Pagination, סינון משולב, חיפוש ומיון בצד השרת
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRequests(
            [FromQuery] RequestFilterParameters parameters,
            CancellationToken cancellationToken)
        {
            var response = await _requestService.GetRequestsAsync(parameters, cancellationToken);
            return Ok(response);
        }

        /// <summary>
        /// שליפת נתונים מסכמים (Aggregations) עבור דשבורד ומדדים עם הגנת Cache
        /// </summary>
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
        {
            var summary = await _requestService.GetSummaryAsync(cancellationToken);
            return Ok(summary);
        }

        /// <summary>
        /// שליפת היסטוריית שינויי הסטטוס עבור פנייה ספציפית (Audit Log History)
        /// </summary>
        [HttpGet("{id}/history")]
        public async Task<IActionResult> GetRequestHistory(
            int id,
            CancellationToken cancellationToken)
        {
            var history = await _requestService.GetRequestHistoryAsync(id, cancellationToken);
            return Ok(history);
        }

        /// <summary>
        /// עדכון סטטוס פנייה עם מנגנון Optimistic Concurrency להגנה מפני Lost Update
        /// </summary>
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(
            int id,
            [FromBody] UpdateRequestStatusDto dto,
            CancellationToken cancellationToken)
        {
            try
            {
                var updatedRequest = await _requestService.UpdateStatusAsync(id, dto, cancellationToken);

                if (updatedRequest == null)
                {
                    return NotFound(new { message = $"פנייה מס' {id} לא נמצאה." });
                }

                return Ok(new
                {
                    message = "הסטטוס עודכן והשינוי תועד בהצלחה",
                    id = updatedRequest.Id,
                    status = (int)updatedRequest.Status,
                    updatedAt = updatedRequest.UpdatedAt,
                    version = Convert.ToBase64String(updatedRequest.Version)
                });
            }
            catch (ArgumentException ex)
            {
                // תפיסת השגיאה הלוגית של הסטטוס הזהה והחזרת 400 BadRequest
                return BadRequest(new { message = ex.Message });
            }
            catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
            {
                // תפיסת התנגשות הגרסאות הרשמית מ-EF Core והחזרת 409 Conflict
                return Conflict(new
                {
                    message = "הפנייה עודכנה על ידי משתמש אחר בזמן שצפית בה. אנא טען את הנתונים מחדש ונסה שוב."
                });
            }
            catch (Exception ex)
            {
                var errorMessage = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new { message = errorMessage });
            }
        }

        /// <summary>
        /// עדכון סטטוס מרוכז של מספר פניות (Bulk Update) באסטרטגיית Partial Success
        /// </summary>
        [HttpPut("bulk-status")]
        public async Task<IActionResult> BulkUpdateStatus(
            [FromBody] BulkUpdateStatusDto dto,
            CancellationToken cancellationToken)
        {
            if (dto.Requests == null || dto.Requests.Count == 0)
            {
                return BadRequest(new { message = "לא נשלחו פניות לעדכון." });
            }

            if (dto.Requests.Count > 100)
            {
                return BadRequest(new { message = "ניתן לעדכן עד 100 פניות בפעולה אחת." });
            }

            var response = await _requestService.BulkUpdateStatusAsync(dto, cancellationToken);
            return Ok(response);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using RequestsManagement.Infrastructure.Data;
using RequestsManagement.Core.DTOs;
using RequestsManagement.Core.Entities;
using RequestsManagement.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace RequestsManagement.Infrastructure.Services
{
    public interface IRequestService
    {
        Task<PagedResponseDto<RequestDto>> GetRequestsAsync(RequestFilterParameters parameters, CancellationToken cancellationToken);
        Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
        Task<IEnumerable<RequestStatusHistoryDto>> GetRequestHistoryAsync(int id, CancellationToken cancellationToken);
        Task<RequestItem> UpdateStatusAsync(int id, UpdateRequestStatusDto dto, CancellationToken cancellationToken);
        Task<BulkUpdateResponseDto> BulkUpdateStatusAsync(BulkUpdateStatusDto dto, CancellationToken cancellationToken);
    }

    public class RequestService : IRequestService
    {
        private readonly AppDbContext _context;
        private readonly ICacheService _cacheService;

        public RequestService(AppDbContext context, ICacheService cacheService)
        {
            _context = context;
            _cacheService = cacheService;
        }

        public RequestService(AppDbContext context)
        {
            _context = context;
            _cacheService = null;
        }


        // מתודה 1: שליפת בקשות, סינון ומיון DB
        public async Task<PagedResponseDto<RequestDto>> GetRequestsAsync(RequestFilterParameters parameters, CancellationToken cancellationToken)
        {
            // ולידציה והגנת ערכי ברירת מחדל למניעת NullReferenceException וקריסות זיכרון
            if (parameters.PageNumber <= 0) parameters.PageNumber = 1;
            if (parameters.PageSize <= 0 || parameters.PageSize > 100) parameters.PageSize = 10;

            var query = _context.Requests.AsNoTracking().AsQueryable();

            if (parameters.Status.HasValue)
            {
                query = query.Where(r => r.Status == parameters.Status.Value);
            }

            if (parameters.Priority.HasValue)
            {
                query = query.Where(r => r.Priority == parameters.Priority.Value);
            }

            if (!string.IsNullOrEmpty(parameters.OrganizationName))
            {
                query = query.Where(r => r.OrganizationName.Contains(parameters.OrganizationName));
            }

            if (!string.IsNullOrEmpty(parameters.AssignedTo))
            {
                query = query.Where(r => r.AssignedTo == parameters.AssignedTo);
            }

            if (parameters.FromDate.HasValue)
            {
                query = query.Where(r => r.CreatedAt >= parameters.FromDate.Value);
            }

            if (parameters.ToDate.HasValue)
            {
                var endOfDay = parameters.ToDate.Value.Date.AddDays(1).AddTicks(-1);
                query = query.Where(r => r.CreatedAt <= endOfDay);
            }

            // חישוב חיפוש טקסטואלי בכותרת ובארגון
            if (!string.IsNullOrEmpty(parameters.SearchTerm))
            {
                query = query.Where(r => r.Title.Contains(parameters.SearchTerm) ||
                                         r.OrganizationName.Contains(parameters.SearchTerm));
            }

            var totalCount = await query.CountAsync(cancellationToken);

            var sortBy = (parameters.SortBy ?? "createdat").ToLower().Trim();
            var isDescending = parameters.IsDescending; 

            query = sortBy switch
            {
                "title" => isDescending ? query.OrderByDescending(r => r.Title) : query.OrderBy(r => r.Title),
                "organizationname" => isDescending ? query.OrderByDescending(r => r.OrganizationName) : query.OrderBy(r => r.OrganizationName),
                "status" => isDescending ? query.OrderByDescending(r => r.Status) : query.OrderBy(r => r.Status),
                "priority" => isDescending ? query.OrderByDescending(r => r.Priority) : query.OrderBy(r => r.Priority),
                _ => isDescending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt)
            };

            // ביצוע דפדוף מדויק בצד השרת ופרוג'קשן ישיר ל-DTO (סעיף 1 במטלה)
            var items = await query
                .Skip((parameters.PageNumber - 1) * parameters.PageSize)
                .Take(parameters.PageSize)
                .Select(r => new RequestDto
                {
                    Id = r.Id,
                    Title = r.Title,
                    OrganizationName = r.OrganizationName,
                    Status = r.Status,
                    Priority = r.Priority,
                    AssignedTo = r.AssignedTo,
                    CreatedAt = r.CreatedAt,
                    UpdatedAt = r.UpdatedAt,
                    Version = r.Version
                })
                .ToListAsync(cancellationToken);

            return new PagedResponseDto<RequestDto>(items, totalCount, parameters.PageNumber, parameters.PageSize);
        }
        // מתודה 2: שליפת נתונים מסכמים (Aggregations) לדשבורד ישירות מה-DB
        public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
        {
            // הגדרת מפתח ייחודי וקבוע עבור ה-Cache
            const string CacheKey = "Dashboard_Summary_Specs";

            // 1. ניסיון שליפה מתוך ה-Cache 
            var cachedSummary = _cacheService.Get<DashboardSummaryDto>(CacheKey);
            if (cachedSummary != null)
            {
                return cachedSummary;
            }

            // 2. Cache Miss - הנתון לא קיים בזיכרון, נשלוף אותו מה-DB (מתבצע פעם אחת בלבד)
            var statusSummaries = await _context.Requests
                .AsNoTracking()
                .GroupBy(r => r.Status)
                .Select(g => new StatusSummaryDto
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken);

            var assigneeSummaries = await _context.Requests
                .AsNoTracking()
                .GroupBy(r => r.AssignedTo)
                .Select(g => new AssigneeSummaryDto
                {
                    AssignedTo = g.Key ?? "לא שויך", 
                    Count = g.Count()
                })
                .ToListAsync(cancellationToken);

            var summary = new DashboardSummaryDto
            {
                StatusSummaries = statusSummaries,
                AssigneeSummaries = assigneeSummaries
            };

            // 3. שמירת התוצאה ב-Cache עם תוקף (Expiration) של 10 דקות)
            _cacheService.Set(CacheKey, summary, TimeSpan.FromMinutes(10));

            return summary;
        }

        // מתודה 3: שליפת היסטוריית שינויים (Audit Log History) לפי מזהה פנייה
        public async Task<IEnumerable<RequestStatusHistoryDto>> GetRequestHistoryAsync(int id, CancellationToken cancellationToken)
        {
            return await _context.RequestStatusHistories
                .AsNoTracking()
                .Where(h => h.RequestItemId == id)
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new RequestStatusHistoryDto
                {
                    Id = h.Id,
                    RequestItemId = h.RequestItemId,
                    OldStatus = h.OldStatus,
                    NewStatus = h.NewStatus,
                    ChangedAt = h.ChangedAt
                })
                .ToListAsync(cancellationToken);
        }
        public async Task<RequestItem> UpdateStatusAsync(int id, UpdateRequestStatusDto dto, CancellationToken cancellationToken)
        {
            var request = await _context.Requests.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (request == null) return null;

            var targetStatus = (RequestStatus)dto.NewStatus;
            if (request.Status == targetStatus)
            {
                throw new ArgumentException("הסטטוס החדש זהה לסטטוס הנוכחי.");
            }

            // עדכון הגרסה המקורית שנקראה באנגולר לצורך בדיקת Concurrency בשמירה
            _context.Entry(request).Property(r => r.Version).OriginalValue = dto.Version;

            var oldStatus = request.Status;
            request.Status = targetStatus;
            request.UpdatedAt = DateTime.UtcNow;

            var historyRecord = new RequestStatusHistory
            {
                RequestItemId = request.Id,
                OldStatus = oldStatus,
                NewStatus = targetStatus,
                ChangedAt = DateTime.UtcNow
            };
            _context.RequestStatusHistories.Add(historyRecord);

            await _context.SaveChangesAsync(cancellationToken);

            return request;
        }

        public async Task<BulkUpdateResponseDto> BulkUpdateStatusAsync(BulkUpdateStatusDto dto, CancellationToken cancellationToken)
        {
            var response = new BulkUpdateResponseDto();
            var targetStatus = (RequestStatus)dto.NewStatus;

            var requestIds = dto.Requests.Select(r => r.Id).ToList();
            var requestsFromDb = await _context.Requests
                .Where(r => requestIds.Contains(r.Id))
                .ToDictionaryAsync(r => r.Id, cancellationToken);

            var itemsToSave = new List<(RequestItem Request, BulkUpdateResultItem Result, byte[] OriginalVersion)>();

            foreach (var itemDto in dto.Requests)
            {
                var resultItem = new BulkUpdateResultItem { Id = itemDto.Id };

                if (!requestsFromDb.TryGetValue(itemDto.Id, out var request))
                {
                    resultItem.IsSuccess = false;
                    resultItem.Message = "הפנייה לא נמצאה.";
                    response.Results.Add(resultItem);
                    response.TotalFailed++;
                    continue;
                }

                if (request.Status == targetStatus)
                {
                    resultItem.IsSuccess = false;
                    resultItem.Message = "הסטטוס החדש זהה לסטטוס הנוכחי.";
                    response.Results.Add(resultItem);
                    response.TotalFailed++;
                    continue;
                }

                var oldStatus = request.Status;
                request.Status = targetStatus;
                request.UpdatedAt = DateTime.UtcNow;

                var historyRecord = new RequestStatusHistory
                {
                    RequestItemId = request.Id,
                    OldStatus = oldStatus,
                    NewStatus = targetStatus,
                    ChangedAt = DateTime.UtcNow
                };
                _context.RequestStatusHistories.Add(historyRecord);

                resultItem.IsSuccess = true;
                resultItem.Message = "הסטטוס עודכן בהצלחה.";

                itemsToSave.Add((request, resultItem, itemDto.Version));
                response.Results.Add(resultItem);
            }

            if (itemsToSave.Any())
            {
                foreach (var item in itemsToSave)
                {
                    _context.Entry(item.Request).Property(r => r.Version).OriginalValue = item.OriginalVersion;
                }

                try
                {
                    await _context.SaveChangesAsync(cancellationToken);

                    _cacheService.Remove("Dashboard_Summary_Specs");

                    // עדכון ה-Versions החדשות שנוצרו אוטומטית ב-DB עבור הפניות שהצליחו
                    foreach (var item in itemsToSave)
                    {
                        item.Result.NewVersion = Convert.ToBase64String(item.Request.Version);
                        response.TotalSuccess++;
                    }
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    foreach (var entry in ex.Entries)
                    {
                        if (entry.Entity is RequestItem failedRequest)
                        {
                            var failedItem = itemsToSave.FirstOrDefault(x => x.Request.Id == failedRequest.Id);
                            if (failedItem.Result != null)
                            {
                                failedItem.Result.IsSuccess = false;
                                failedItem.Result.Message = "שגיאת התנגשות: הפנייה עודכנה על ידי משתמש אחר במקביל.";
                                failedItem.Result.NewVersion = null;
                                response.TotalSuccess--;
                                response.TotalFailed++;
                            }
                        }
                    }

                    _context.ChangeTracker.Clear();
                }
                catch (Exception ex)
                {
                    // טיפול בשגיאות כלליות חריגות ברמת ה-Database Save
                    foreach (var item in itemsToSave)
                    {
                        if (item.Result.IsSuccess) 
                        {
                            item.Result.IsSuccess = false;
                            item.Result.Message = ex.InnerException?.Message ?? ex.Message;
                            response.TotalFailed++;
                        }
                    }
                    _context.ChangeTracker.Clear();
                }
            }

            response.TotalProcessed = dto.Requests.Count;
            return response;
        }
    }
} 

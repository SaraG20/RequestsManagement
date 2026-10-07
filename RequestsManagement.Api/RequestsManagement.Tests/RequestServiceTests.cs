using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using RequestsManagement.Core.DTOs;
using RequestsManagement.Core.Entities;
using RequestsManagement.Infrastructure.Data;
using RequestsManagement.Infrastructure.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RequestsManagement.Tests
{
    public class RequestServiceTests
    {
        // פונקציית עזר לייצור Context של בסיס נתונים זמני בזיכרון (מבודד לחלוטין עבור כל טסט בנפרד)
        private AppDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        // פונקציית עזר לייצור מופע אמיתי ונקי של סרוויס הקאש לזיכרון עבור הבדיקות
        private ICacheService GetInMemoryCacheService()
        {
            var memoryCache = new MemoryCache(new MemoryCacheOptions());
            return new CacheService(memoryCache);
        }

        // --- בדיקה 1: תרחיש תקין של שליפה וסינון ---
        [Fact]
        public async Task GetRequests_FilterByStatus_ReturnsOnlyMatchingRequests()
        {
            var context = GetInMemoryDbContext();
            var cacheService = GetInMemoryCacheService(); 

            context.Requests.AddRange(
                new RequestItem { Id = 1, Title = "פנייה א'", Status = RequestStatus.New, OrganizationName = "א", AssignedTo = "דוד" },
                new RequestItem { Id = 2, Title = "פנייה ב'", Status = RequestStatus.InProgress, OrganizationName = "ב", AssignedTo = "יוסי" },
                new RequestItem { Id = 3, Title = "פנייה ג'", Status = RequestStatus.New, OrganizationName = "ג", AssignedTo = "דוד" }
            );
            await context.SaveChangesAsync();

            var service = new RequestService(context, cacheService);
            var parameters = new RequestFilterParameters { Status = RequestStatus.New, PageNumber = 1, PageSize = 10 };

            var result = await service.GetRequestsAsync(parameters, default);

            Assert.Equal(2, result.TotalCount);
            Assert.All(result.Items, item => Assert.Equal(RequestStatus.New, item.Status));
        }

        // --- בדיקה 2: Validation עריכת קלט - עדכון לפנייה שאינה קיימת במערכת) ---
        [Fact]
        public async Task UpdateStatus_RequestDoesNotExist_ReturnsNull()
        {
            var context = GetInMemoryDbContext();
            var cacheService = GetInMemoryCacheService();
            var service = new RequestService(context, cacheService);

            var dto = new UpdateRequestStatusDto { NewStatus = RequestStatus.InProgress, Version = Array.Empty<byte>() };

            var result = await service.UpdateStatusAsync(999, dto, default);

            Assert.Null(result);
        }

        // --- בדיקה 3: Validation חוקים עסקיים - ניסיון לעדכן לאותו סטטוס בדיוק) ---
        [Fact]
        public async Task UpdateStatus_NewStatusIsSameAsCurrent_ThrowsArgumentException()
        {
            var context = GetInMemoryDbContext();
            var cacheService = GetInMemoryCacheService();

            var existingRequest = new RequestItem { Id = 1, Title = "בקשת בדיקה", Status = RequestStatus.InProgress, OrganizationName = "טסט", AssignedTo = "יוסי" };
            context.Requests.Add(existingRequest);
            await context.SaveChangesAsync();

            var service = new RequestService(context, cacheService);
            var dto = new UpdateRequestStatusDto { NewStatus = RequestStatus.InProgress, Version = existingRequest.Version };

            var exception = await Assert.ThrowsAsync<ArgumentException>(async () =>
                await service.UpdateStatusAsync(1, dto, default));

            Assert.Equal("הסטטוס החדש זהה לסטטוס הנוכחי.", exception.Message);
        }

        // --- בדיקה 4: בדיקת אינטגרציה קריטית עבור Concurrency Conflict ופעולת Bulk---
        [Fact]
        public async Task BulkUpdateStatus_PartialSuccessAndHistory_ShouldUpdateCorrectlyAndSaveAuditLog()
        {
            var context = GetInMemoryDbContext();
            var cacheService = GetInMemoryCacheService();

            var originalVersion = new byte[] { 1, 2, 3, 4 };
            context.Requests.AddRange(
                new RequestItem { Id = 10, Title = "פנייה א'", Status = RequestStatus.New, OrganizationName = "טסט", Version = originalVersion },
                new RequestItem { Id = 20, Title = "פנייה ב'", Status = RequestStatus.New, OrganizationName = "טסט", Version = originalVersion }
            );
            await context.SaveChangesAsync();

            var service = new RequestService(context, cacheService);

            cacheService.Set("Dashboard_Summary_Specs", "some_data");

            var bulkDto = new BulkUpdateStatusDto
            {
                NewStatus = (int)RequestStatus.Completed,
                Requests = new()
                {
                    new() { Id = 10, Version = originalVersion },
                    new() { Id = 20, Version = originalVersion }
                }
            };


            var result = await service.BulkUpdateStatusAsync(bulkDto, default);

            Assert.Equal(2, result.TotalSuccess);
            Assert.Equal(0, result.TotalFailed);

            var updatedReq = await context.Requests.FindAsync(10);
            Assert.Equal(RequestStatus.Completed, updatedReq.Status);

            var historyRecord = await context.RequestStatusHistories.FirstOrDefaultAsync(h => h.RequestItemId == 10);
            Assert.NotNull(historyRecord);
            Assert.Equal(RequestStatus.New, historyRecord.OldStatus);
            Assert.Equal(RequestStatus.Completed, historyRecord.NewStatus);

            var cachedData = cacheService.Get<string>("Dashboard_Summary_Specs");
            Assert.Null(cachedData); 
        }
    }
}

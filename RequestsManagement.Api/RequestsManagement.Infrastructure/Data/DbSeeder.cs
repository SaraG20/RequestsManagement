using Microsoft.EntityFrameworkCore;
using RequestsManagement.Core.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace RequestsManagement.Infrastructure.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            if (await context.Requests.AnyAsync())
            {
                return;
            }

            var random = new Random();
            var organizations = new[] { "משרד הבריאות", "בנק לאומי", "חברת החשמל", "אלביט מערכות", "סלקום", "רפאל" };
            var assignees = new[] { "דוד", "יוסי", "מיכל", "אבי", "רוני" };

            int totalRecords = 100000;
            int batchSize = 10000; // הזרקה במנות של 10,000 למניעת קריסת זיכרון ופסק זמן
            var currentBatch = new List<RequestItem>();

            for (int i = 1; i <= totalRecords; i++)
            {
                var createdAt = DateTime.UtcNow.AddDays(-random.Next(1, 180));

                var request = new RequestItem
                {
                    Title = $"פנייה דחופה בנושא תמיכה טכנית מס' {i}",
                    OrganizationName = organizations[random.Next(organizations.Length)],
                    Status = (RequestStatus)random.Next(0, 4),
                    Priority = (RequestPriority)random.Next(0, 3),
                    AssignedTo = assignees[random.Next(assignees.Length)],
                    CreatedAt = createdAt,
                    UpdatedAt = createdAt
                };


                currentBatch.Add(request);

                if (i % batchSize == 0 || i == totalRecords)
                {
                    await context.Requests.AddRangeAsync(currentBatch);
                    await context.SaveChangesAsync();

                    // ניקוי ה-Change Tracker 
                    context.ChangeTracker.Clear();
                    currentBatch.Clear();
                }
            }
        }
    }
}

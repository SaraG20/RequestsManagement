using RequestsManagement.Core.Entities;

namespace RequestsManagement.Core.DTOs
{
    public class RequestFilterParameters
    {
        // Pagination
        private int _pageSize = 10;
        private const int MaxPageSize = 100;

        public int PageNumber { get; set; } = 1;

        public int PageSize
        {
            get => _pageSize;
            set => _pageSize = (value > MaxPageSize) ? MaxPageSize : (value < 1 ? 10 : value);
        }

        // Filtering
        public RequestStatus? Status { get; set; }
        public RequestPriority? Priority { get; set; }
        public string? OrganizationName { get; set; }
        public string? AssignedTo { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        // Text Search (Title or OrganizationName)
        public string? SearchTerm { get; set; }

        // Sorting
        public string SortBy { get; set; } = "CreatedAt";
        public bool IsDescending { get; set; } = true;
    }
}
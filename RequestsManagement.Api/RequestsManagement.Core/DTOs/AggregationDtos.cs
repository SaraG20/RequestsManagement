using RequestsManagement.Core.Entities;

namespace RequestsManagement.Core.DTOs
{
    public class StatusSummaryDto
    {
        public RequestStatus Status { get; set; }
        public int Count { get; set; }
    }

    public class AssigneeSummaryDto
    {
        public string AssignedTo { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class DashboardSummaryDto
    {
        public IEnumerable<StatusSummaryDto> StatusSummaries { get; set; } = Enumerable.Empty<StatusSummaryDto>();
        public IEnumerable<AssigneeSummaryDto> AssigneeSummaries { get; set; } = Enumerable.Empty<AssigneeSummaryDto>();
    }
}
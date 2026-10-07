using RequestsManagement.Core.Entities;

namespace RequestsManagement.Core.DTOs
{
    public class RequestStatusHistoryDto
    {
        public int Id { get; set; }
        public int RequestItemId { get; set; }
        public RequestStatus OldStatus { get; set; }
        public RequestStatus NewStatus { get; set; }
        public DateTime ChangedAt { get; set; }
    }
}
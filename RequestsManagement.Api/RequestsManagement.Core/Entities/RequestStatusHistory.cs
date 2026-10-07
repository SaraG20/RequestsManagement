namespace RequestsManagement.Core.Entities
{
    public class RequestStatusHistory
    {
        public int Id { get; set; }
        public int RequestItemId { get; set; }
        public RequestStatus OldStatus { get; set; }
        public RequestStatus NewStatus { get; set; }
        public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
        public RequestItem? RequestItem { get; set; }
    }
}
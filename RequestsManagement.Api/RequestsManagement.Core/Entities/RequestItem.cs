using System.ComponentModel.DataAnnotations;

namespace RequestsManagement.Core.Entities
{
    public enum RequestStatus
    {
        New,
        InProgress,
        Waiting,
        Completed
    }

    public enum RequestPriority
    {
        Low,
        Medium,
        High
    }

    public class RequestItem
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string OrganizationName { get; set; } = string.Empty;

        public RequestStatus Status { get; set; } = RequestStatus.New;

        public RequestPriority Priority { get; set; } = RequestPriority.Low;

        [MaxLength(100)]
        public string AssignedTo { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [Timestamp]
        public byte[] Version { get; set; } = Array.Empty<byte>();
    }
}                                          
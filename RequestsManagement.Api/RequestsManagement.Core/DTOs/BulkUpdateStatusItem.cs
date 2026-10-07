using System.ComponentModel.DataAnnotations;
using RequestsManagement.Core.Entities;

namespace RequestsManagement.Core.DTOs
{
    public class BulkUpdateStatusItem
    {
        public int Id { get; set; }
        public byte[] Version { get; set; } = Array.Empty<byte>();
    }

    public class BulkUpdateStatusDto
    {
        [Required]
        public List<BulkUpdateStatusItem> Requests { get; set; } = new();

        [Required]
        public int NewStatus { get; set; } 
    }

    public class BulkUpdateResultItem
    {
        public int Id { get; set; }
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? NewVersion { get; set; } // Base64 עבור אנגולר
    }

    public class BulkUpdateResponseDto
    {
        public List<BulkUpdateResultItem> Results { get; set; } = new();
        public int TotalProcessed { get; set; }
        public int TotalSuccess { get; set; }
        public int TotalFailed { get; set; }
    }
}

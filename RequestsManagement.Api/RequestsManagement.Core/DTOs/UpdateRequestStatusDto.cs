using RequestsManagement.Core.Entities;
using System.Text.Json.Serialization;

namespace RequestsManagement.Core.DTOs
{
    public class UpdateRequestStatusDto
    {
        public RequestStatus NewStatus { get; set; }
        public byte[] Version { get; set; } = Array.Empty<byte>();
    }
}
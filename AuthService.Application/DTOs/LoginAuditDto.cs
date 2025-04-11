namespace AuthService.Application.DTOs
{
    public class LoginAuditDto
    {
        public string Email { get; set; }
        public string Reason { get; set; }
        public string Ip { get; set; }
        public string RequestId { get; set; }
        public DateTime Timestamp { get; set; }
    }
}

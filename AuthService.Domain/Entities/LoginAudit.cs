using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Domain.Entities
{
    public class LoginAudit
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Email { get; set; }
        public string Reason { get; set; }
        public string Ip { get; set; }
        public string RequestId { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}

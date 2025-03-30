using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Application.DTOs
{
    public class UserTokenPayloadDto
    {
        public string Id { get; set; }
        public string Email { get; set; }
    }

}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Common.Exceptions
{
    public class InvalidCredentialsException : BusinessException
    {
        public InvalidCredentialsException()
            : base("Email ou senha incorretos.", 401) { }
    }
}

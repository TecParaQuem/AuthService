using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Common.Exceptions
{
    public class UserLockedException : BusinessException
    {
        public UserLockedException()
            : base("Usuário bloqueado. Tente novamente mais tarde.", 403) { }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Common.Exceptions
{
    public class TooManyAttemptsException : BusinessException
    {
        public TooManyAttemptsException()
            : base("Muitas tentativas. Aguarde antes de tentar novamente.", 429) { }
    }
}

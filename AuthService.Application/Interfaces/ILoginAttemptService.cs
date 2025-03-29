using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AuthService.Application.Interfaces
{
    public interface ILoginAttemptService
    {
        Task<bool> IsBlockedAsync(string email);
        Task IncrementAsync(string email);
        Task ResetAsync(string email);
    }

}

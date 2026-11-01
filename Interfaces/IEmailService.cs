using System.Threading.Tasks;

namespace sigao.api.Interfaces
{
    public interface IEmailService
    {
        Task SendPasswordResetEmailAsync(string email, string token);
    }
}

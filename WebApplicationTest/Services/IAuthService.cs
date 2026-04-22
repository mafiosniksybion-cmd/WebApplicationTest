using WebApplicationTest.Models;

namespace WebApplicationTest.Services
{
    public interface IAuthService
    {
        string GenerateJwtToken(User user);
    }
}

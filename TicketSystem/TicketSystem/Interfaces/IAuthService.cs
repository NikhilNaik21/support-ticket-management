using TicketSystem.DTOs.Auth;

namespace TicketSystem.Interfaces
{
    public interface IAuthService
    {
        
        Task<UserResponse?> RegisterAsync(RegisterRequest request, CancellationToken ct);
      
        Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct);
    }
}

using Microsoft.EntityFrameworkCore;
using TicketSystem.Data;
using TicketSystem.DTOs.Auth;
using TicketSystem.Enums;
using TicketSystem.Interfaces;
using TicketSystem.Models;

namespace TicketSystem.Services
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _db;
        private readonly ITokenService _tokenService;

        public AuthService(AppDbContext db, ITokenService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        /// <summary>Public registration. The role is ALWAYS User - the request has no role field.</summary>
        public async Task<UserResponse?> RegisterAsync(RegisterRequest request, CancellationToken ct)
        {
            var email = request.Email.Trim().ToLowerInvariant();

            if (await _db.Users.AnyAsync(u => u.Email == email, ct))
                return null; // email already used

            var user = new User
            {
                Name = request.Name.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = UserRole.User
            };

            _db.Users.Add(user);

            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Two requests registered the same email at the same time (unique index hit).
                return null;
            }

            return new UserResponse
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                Role = user.Role.ToString()
            };
        }

        /// <summary>Returns null when the email or password is wrong.</summary>
        public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken ct)
        {
            var email = request.Email.Trim().ToLowerInvariant();

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
            if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return null;

            var (token, expiresAt) = _tokenService.CreateToken(user);

            return new AuthResponse
            {
                Token = token,
                ExpiresAt = expiresAt,
                User = new UserResponse
                {
                    Id = user.Id,
                    Name = user.Name,
                    Email = user.Email,
                    Role = user.Role.ToString()
                }
            };
        }
    }
}

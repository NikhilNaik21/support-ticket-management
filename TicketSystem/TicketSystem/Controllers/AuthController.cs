using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TicketSystem.DTOs.Auth;
using TicketSystem.Exceptions;
using TicketSystem.Interfaces;

namespace TicketSystem.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>Public registration. creates a User (not an Admin).</summary>
        [HttpPost("register")]
        [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        {
            var user = await _authService.RegisterAsync(request, ct);

            if (user == null)
            {
                throw new ConflictException("An account with this email already exists.");
            }

            return StatusCode(StatusCodes.Status201Created, user);
        }

        [HttpPost("login")]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        {
            var result = await _authService.LoginAsync(request, ct);

            if (result == null)
            {
                throw new UnauthorizedException("Invalid email or password.");
            }

            return Ok(result);
        }
    }
}


using System.Security.Claims;
using Accounting.Application.DTOs.Auth;
using Accounting.Application.Interfaces;
using Accounting.Application.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Accounting.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(
        typeof(AuthResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request)
    {
        var response = await _authService.LoginAsync(request);

        if (response is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Authentication failed",
                Detail = "Invalid credentials or unavailable account."
            });
        }

        return Ok(response);
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpPost("register")]
    [ProducesResponseType(
        typeof(UserDto),
        StatusCodes.Status201Created)]
    public async Task<ActionResult<UserDto>> Register(
        [FromBody] RegisterRequest request)
    {
        var user = await _authService.RegisterAsync(request);

        return StatusCode(
            StatusCodes.Status201Created, user);
    }

    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> Me()
    {
        var subject = User.FindFirstValue("sub");

        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        return Ok(
            await _authService.GetByIdAsync(userId));
    }
}

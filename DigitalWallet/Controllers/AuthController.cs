using DigitalWallet.Interfaces;
using DigitalWallet.Models;
using Microsoft.AspNetCore.Mvc;

namespace DigitalWallet.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var user = new User { Username = dto.Username, Email = dto.Email, Role = dto.Role ?? "User" };
        var token = await _authService.RegisterAsync(user, dto.Password);
        return Ok(new { Token = token });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        var token = await _authService.LoginAsync(dto.Username, dto.Password);
        return Ok(new { Token = token });
    }
}

public record RegisterDto(string Username, string Email, string Password, string? Role);
public record LoginDto(string Username, string Password);

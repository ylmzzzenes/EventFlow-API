using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventFlow.API.DTOs;
using EventFlow.API.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace EventFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IConfiguration _configuration;

    public AuthController(UserManager<AppUser> userManager, IConfiguration configuration)
    {
        _userManager = userManager;
        _configuration = configuration;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto registerDto)
    {
        var user = new AppUser
        {
            UserName = registerDto.UserName,
            Email = registerDto.Email
        };

        var result = await _userManager.CreateAsync(user, registerDto.Password);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(error => error.Description).ToList();
            return BadRequest(new { errors });
        }

        // Yeni kullanıcılar varsayılan olarak User rolünü alır.
        var roleResult = await _userManager.AddToRoleAsync(user, Roles.User);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            var errors = roleResult.Errors.Select(error => error.Description).ToList();
            return BadRequest(new { errors });
        }

        return Created(
            string.Empty,
            new
            {
                user.Id,
                user.UserName,
                user.Email,
                roles = new[] { Roles.User }
            });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto loginDto)
    {
        var user = await _userManager.FindByNameAsync(loginDto.UserName);

        if (user is null)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var isPasswordValid = await _userManager.CheckPasswordAsync(user, loginDto.Password);

        if (!isPasswordValid)
        {
            return Unauthorized(new { message = "Invalid username or password." });
        }

        var roles = await _userManager.GetRolesAsync(user);
        var token = CreateJwtToken(user, roles);

        return Ok(new { token, roles });
    }

    // Yalnızca Admin: Organizer veya Admin rolü atayabilir.
    [Authorize(Roles = Roles.Admin)]
    [HttpPost("assign-role")]
    public async Task<IActionResult> AssignRole(AssignRoleDto assignRoleDto)
    {
        if (!Roles.All.Contains(assignRoleDto.Role))
        {
            return BadRequest(new { message = $"Invalid role. Allowed roles: {string.Join(", ", Roles.All)}" });
        }

        var user = await _userManager.FindByNameAsync(assignRoleDto.UserName);

        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        if (await _userManager.IsInRoleAsync(user, assignRoleDto.Role))
        {
            return Conflict(new { message = $"User already has the '{assignRoleDto.Role}' role." });
        }

        var result = await _userManager.AddToRoleAsync(user, assignRoleDto.Role);

        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(error => error.Description).ToList();
            return BadRequest(new { errors });
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            user.UserName,
            roles
        });
    }

    private string CreateJwtToken(AppUser user, IList<string> roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? string.Empty),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var expirationMinutes = int.Parse(_configuration["Jwt:ExpirationInMinutes"]!);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expirationMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

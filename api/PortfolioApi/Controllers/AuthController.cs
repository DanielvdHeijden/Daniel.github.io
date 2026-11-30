using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Dtos;

namespace PortfolioApi.Controllers;

// Aanvulling op MapIdentityApi: die heeft geen logout en geeft geen rollen terug.
[ApiController]
[Route("api/auth")]
[Authorize]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AuthController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    // GET /api/auth/me
    [HttpGet("me")]
    public async Task<ActionResult<GebruikerDto>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        return Ok(new GebruikerDto
        {
            Id = user.Id,
            Email = user.Email ?? "",
            Rollen = (await _userManager.GetRolesAsync(user)).ToList()
        });
    }
}

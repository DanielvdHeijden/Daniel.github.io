using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Dtos;

namespace PortfolioApi.Controllers;

// Registreren en inloggen doet het Identity framework zelf (MapIdentityApi in Program.cs).
// Het framework heeft alleen geen route om uit te loggen, en /manage/info geeft geen rollen terug.
// Deze twee kleine routes vullen dat aan.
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
    // Verwijdert de authenticatiecookie.
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    // GET /api/auth/me
    // Wie is er ingelogd en met welke rollen? Handig voor de latere SPA.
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

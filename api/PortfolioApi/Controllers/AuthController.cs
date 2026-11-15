using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;

namespace PortfolioApi.Controllers;

// Registratie, login en logout met ASP.NET Core Identity.
// Na een geslaagde login stuurt de API een authenticatiecookie mee (HttpOnly).
// Een SPA kan zich later met dezelfde routes aanmelden.
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;

    public AuthController(UserManager<IdentityUser> userManager, SignInManager<IdentityUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // POST /api/auth/register
    // Maakt een gebruiker aan en geeft die altijd (en alleen) de rol Gast.
    [HttpPost("register")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<GebruikerDto>> Register(RegisterDto dto)
    {
        var user = new IdentityUser { UserName = dto.Email, Email = dto.Email };

        var result = await _userManager.CreateAsync(user, dto.Wachtwoord);
        if (!result.Succeeded) return IdentityFout(result);

        result = await _userManager.AddToRoleAsync(user, Roles.Gast);
        if (!result.Succeeded) return IdentityFout(result);

        return Created("/api/auth/me", await NaarDto(user));
    }

    // POST /api/auth/login
    // Bij succes zet SignInManager de authenticatiecookie in de response.
    [HttpPost("login")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<GebruikerDto>> Login(LoginDto dto)
    {
        var result = await _signInManager.PasswordSignInAsync(
            dto.Email, dto.Wachtwoord, isPersistent: false, lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            // Bewust dezelfde melding voor "onbekend e-mailadres" en "fout wachtwoord".
            return Problem(title: "Ongeldige inloggegevens", statusCode: StatusCodes.Status401Unauthorized);
        }

        var user = await _userManager.FindByEmailAsync(dto.Email);
        return Ok(await NaarDto(user!));
    }

    // POST /api/auth/logout
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    // GET /api/auth/me
    // Handig voor de latere SPA: wie is er ingelogd en met welke rollen?
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<GebruikerDto>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        return Ok(await NaarDto(user));
    }

    private async Task<GebruikerDto> NaarDto(IdentityUser user) => new()
    {
        Id = user.Id,
        Email = user.Email ?? "",
        Rollen = (await _userManager.GetRolesAsync(user)).ToList()
    };

    // Zet Identity-fouten (bijv. zwak wachtwoord, e-mail al in gebruik) om naar een 400 ValidationProblem.
    private ActionResult IdentityFout(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }
        return ValidationProblem(ModelState);
    }
}

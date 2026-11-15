using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

// Beveiligde beheerroute (uitbreiding): een Admin maakt van een Gast een Editor.
[ApiController]
[Route("api/admin")]
[Authorize(Policy = Policies.Beheer)]
public class AdminController : ControllerBase
{
    private readonly RolService _rolService;

    public AdminController(RolService rolService)
    {
        _rolService = rolService;
    }

    // POST /api/admin/editors
    [HttpPost("editors")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GebruikerDto>> MaakEditor(RolToekennenDto dto)
    {
        var gebruiker = await _rolService.KenRolToeAsync(dto.Email, Roles.Editor);
        if (gebruiker == null) return NotFound();

        return Ok(gebruiker);
    }
}

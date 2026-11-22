using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

// HTTP-laag voor projecten: ontvangt het request en kiest het juiste HTTP-resultaat.
// De echte logica zit in ProjectService.
// Fouten gaan altijd als ProblemDetails terug (400 validatie, 401/403 rechten, 404 niet gevonden).
[ApiController]
[Route("api/projects")]
public class ProjectsController : ControllerBase
{
    private readonly ProjectService _service;

    public ProjectsController(ProjectService service)
    {
        _service = service;
    }

    // GET /api/projects
    [HttpGet]
    public async Task<ActionResult<List<ProjectDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    // GET /api/projects/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProjectDto>> GetById(int id)
    {
        var project = await _service.GetByIdAsync(id);
        if (project == null) return ProjectNietGevonden(id);

        return Ok(project);
    }

    // POST /api/projects
    [HttpPost]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<ActionResult<ProjectDto>> Create(ProjectCreateDto dto)
    {
        var project = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = project.Id }, project);
    }

    // PUT /api/projects/5
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<IActionResult> Update(int id, ProjectUpdateDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        if (!updated) return ProjectNietGevonden(id);

        return NoContent();
    }

    // DELETE /api/projects/5
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted) return ProjectNietGevonden(id);

        return NoContent();
    }

    // Eén plek voor de 404-melding, zodat die overal hetzelfde is.
    private ObjectResult ProjectNietGevonden(int id) => Problem(
        title: "Project niet gevonden",
        detail: $"Er bestaat geen project met id {id}.",
        statusCode: StatusCodes.Status404NotFound);
}

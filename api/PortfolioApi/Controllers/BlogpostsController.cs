using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PortfolioApi.Auth;
using PortfolioApi.Dtos;
using PortfolioApi.Services;

namespace PortfolioApi.Controllers;

// HTTP-laag voor blogposts; de logica zit in BlogpostService.
[ApiController]
[Route("api/blogposts")]
public class BlogpostsController : ControllerBase
{
    private readonly BlogpostService _service;

    public BlogpostsController(BlogpostService service)
    {
        _service = service;
    }

    // GET /api/blogposts
    [HttpGet]
    public async Task<ActionResult<List<BlogpostDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    // GET /api/blogposts/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<BlogpostDto>> GetById(int id)
    {
        var blogpost = await _service.GetByIdAsync(id);
        if (blogpost == null) return BlogpostNietGevonden(id);

        return Ok(blogpost);
    }

    // POST /api/blogposts
    [HttpPost]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<ActionResult<BlogpostDto>> Create(BlogpostCreateDto dto)
    {
        var blogpost = await _service.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = blogpost.Id }, blogpost);
    }

    // PUT /api/blogposts/5
    [HttpPut("{id:int}")]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<IActionResult> Update(int id, BlogpostUpdateDto dto)
    {
        var updated = await _service.UpdateAsync(id, dto);
        if (!updated) return BlogpostNietGevonden(id);

        return NoContent();
    }

    // DELETE /api/blogposts/5
    [HttpDelete("{id:int}")]
    [Authorize(Policy = Policies.Schrijven)] // alleen Editor of Admin; anders 401/403
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _service.DeleteAsync(id);
        if (!deleted) return BlogpostNietGevonden(id);

        return NoContent();
    }

    private ObjectResult BlogpostNietGevonden(int id) => Problem(
        title: "Blogpost niet gevonden",
        detail: $"Er bestaat geen blogpost met id {id}.",
        statusCode: StatusCodes.Status404NotFound);
}

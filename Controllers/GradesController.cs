using Microsoft.AspNetCore.Mvc;
using Siemens.Internship2026.GradeBook.Services;

namespace Siemens.Internship2026.GradeBook.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GradesController : ControllerBase
{
    private readonly IGradeService _service;
    private readonly ILogger<GradesController> _logger;

    public GradesController(IGradeService service, ILogger<GradesController> logger)
    {
        _service = service;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        _logger.LogInformation("GET api/grades called");
        var grades = await _service.GetAllAsync();
        return Ok(grades);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        _logger.LogInformation("GET api/grades/{Id} called", id);
        var grade = await _service.GetByIdAsync(id);
        if (grade is null)
        {
            _logger.LogWarning("Grade {Id} not found", id);
            return NotFound();
        }
        return Ok(grade);
    }

    [HttpGet("top/{n:int:min(1)}")]
    public async Task<IActionResult> GetTopPassingActive(int n)
    {
        _logger.LogInformation("GET api/grades/top/{N} called", n);
        var grades = await _service.GetTopPassingActiveAsync(n);
        return Ok(grades);
    }
}

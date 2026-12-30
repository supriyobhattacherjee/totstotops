namespace TotsToTops.WebApi.Controllers;

using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;

[ApiController]
[Route("api/admin/students")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
public sealed class AdminStudentsController : ControllerBase
{
    private readonly IStudentAccountService _service;

    public AdminStudentsController(IStudentAccountService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<StudentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentDto>>> GetStudents([FromQuery] string? search, CancellationToken ct) =>
        Ok(await _service.GetStudentsAsync(search, ct));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> GetStudent(Guid id, CancellationToken ct) =>
        Ok(await _service.GetStudentAsync(id, ct));

    [HttpPost]
    [ProducesResponseType(typeof(CreateStudentResultDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CreateStudentResultDto>> CreateStudent(CreateStudentRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        var created = await _service.CreateStudentAsync(request, ct);
        return CreatedAtAction(nameof(GetStudent), new { id = created.Student.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> UpdateStudent(Guid id, UpdateStudentByAdminRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateStudentAsync(id, request, ct));
    }

    [HttpPost("{id:guid}/reset-password")]
    [ProducesResponseType(typeof(ResetStudentPasswordResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ResetStudentPasswordResultDto>> ResetPassword(
        Guid id,
        ResetStudentPasswordRequest? request,
        CancellationToken ct)
    {
        var payload = request ?? new ResetStudentPasswordRequest();
        var invalid = await ValidateAsync(payload, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.ResetPasswordAsync(id, payload, ct));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteStudent(Guid id, CancellationToken ct)
    {
        await _service.DeleteStudentAsync(id, ct);
        return NoContent();
    }

    private async Task<ObjectResult?> ValidateAsync<T>(T request, CancellationToken ct)
    {
        var validator = HttpContext.RequestServices.GetService<IValidator<T>>();
        if (validator is null) return null;
        var result = await validator.ValidateAsync(request, ct);
        if (result.IsValid) return null;
        var errors = result.Errors.GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return BadRequest(new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest });
    }
}

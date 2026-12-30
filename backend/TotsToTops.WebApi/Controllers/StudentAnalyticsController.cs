namespace TotsToTops.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;

[ApiController]
[Route("api/analytics/student")]
[Produces("application/json")]
public sealed class StudentAnalyticsController : ControllerBase
{
    private readonly IStudentLearningService _service;

    public StudentAnalyticsController(IStudentLearningService service) => _service = service;

    [HttpGet("{studentId:guid}/summary")]
    [ProducesResponseType(typeof(StudentAnalyticsSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StudentAnalyticsSummaryDto>> GetSummary(Guid studentId, CancellationToken ct) =>
        Ok(await _service.GetStudentSummaryAsync(studentId, ct));
}

namespace TotsToTops.WebApi.Controllers;

using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using TotsToTops.Application.Abstractions;
using TotsToTops.Application.Common;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;

[ApiController]
[Route("api/auth/student")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
public sealed class StudentAuthController : ControllerBase
{
    private readonly IStudentAccountService _service;
    private readonly ITokenService _tokenService;

    public StudentAuthController(IStudentAccountService service, ITokenService tokenService)
    {
        _service = service;
        _tokenService = tokenService;
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(StudentLoginResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentLoginResponse>> Login(StudentLoginRequest request, CancellationToken ct)
    {
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.LoginAsync(request, ct));
    }

    [HttpGet("me")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> GetMe(CancellationToken ct)
    {
        var claims = RequireAuthenticatedStudent();
        return Ok(await _service.GetCurrentStudentAsync(claims.StudentId, ct));
    }

    [HttpPost("complete-onboarding")]
    [ProducesResponseType(typeof(StudentLoginResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentLoginResponse>> CompleteOnboarding(
        CompleteFirstLoginRequest request,
        CancellationToken ct)
    {
        var claims = RequireAuthenticatedStudent();
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.CompleteFirstLoginAsync(claims.StudentId, request, ct));
    }

    [HttpPut("profile")]
    [ProducesResponseType(typeof(StudentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentDto>> UpdateProfile(
        UpdateStudentProfileRequest request,
        CancellationToken ct)
    {
        var claims = RequireAuthenticatedStudent();
        var invalid = await ValidateAsync(request, ct);
        if (invalid is not null) return invalid;
        return Ok(await _service.UpdateProfileAsync(claims.StudentId, request, ct));
    }

    private AuthenticatedStudentClaims RequireAuthenticatedStudent()
    {
        var authHeader = Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(authHeader) ||
            !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException("Missing or invalid Authorization header.");
        }

        var token = authHeader["Bearer ".Length..].Trim();
        return _tokenService.ValidateStudentToken(token)
            ?? throw new UnauthorizedException("Your session has expired. Please sign in again.");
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

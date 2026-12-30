namespace TotsToTops.Application;

using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using TotsToTops.Application.Dtos;
using TotsToTops.Application.Services;
using TotsToTops.Application.Validation;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAdminCurriculumService, AdminCurriculumService>();
        services.AddScoped<IStudentLearningService, StudentLearningService>();
        services.AddScoped<IStudentAccountService, StudentAccountService>();
        services.AddSingleton<LearningJudgmentService>();

        services.AddScoped<IValidator<CreateBoardRequest>, CreateBoardValidator>();
        services.AddScoped<IValidator<UpdateBoardRequest>, UpdateBoardValidator>();
        services.AddScoped<IValidator<CreateClassLevelRequest>, CreateClassLevelValidator>();
        services.AddScoped<IValidator<UpdateClassLevelRequest>, UpdateClassLevelValidator>();
        services.AddScoped<IValidator<CreateSubjectRequest>, CreateSubjectValidator>();
        services.AddScoped<IValidator<UpdateSubjectRequest>, UpdateSubjectValidator>();
        services.AddScoped<IValidator<CreateSkillTagRequest>, CreateSkillTagValidator>();
        services.AddScoped<IValidator<UpdateSkillTagRequest>, UpdateSkillTagValidator>();
        services.AddScoped<IValidator<CreateQuestionSetRequest>, CreateQuestionSetValidator>();
        services.AddScoped<IValidator<UpdateQuestionSetRequest>, UpdateQuestionSetValidator>();
        services.AddScoped<IValidator<CreateQuestionRequest>, CreateQuestionValidator>();
        services.AddScoped<IValidator<UpdateQuestionRequest>, UpdateQuestionValidator>();
        services.AddScoped<IValidator<BulkImportRequest>, BulkImportValidator>();
        services.AddScoped<IValidator<CreateWorkflowRequest>, CreateWorkflowValidator>();
        services.AddScoped<IValidator<UpdateWorkflowRequest>, UpdateWorkflowValidator>();
        services.AddScoped<IValidator<SubmitStudentAttemptRequest>, SubmitStudentAttemptValidator>();
        services.AddScoped<IValidator<CreateStudentRequest>, CreateStudentValidator>();
        services.AddScoped<IValidator<UpdateStudentByAdminRequest>, UpdateStudentByAdminValidator>();
        services.AddScoped<IValidator<ResetStudentPasswordRequest>, ResetStudentPasswordValidator>();
        services.AddScoped<IValidator<StudentLoginRequest>, StudentLoginValidator>();
        services.AddScoped<IValidator<CompleteFirstLoginRequest>, CompleteFirstLoginValidator>();
        services.AddScoped<IValidator<UpdateStudentProfileRequest>, UpdateStudentProfileValidator>();
        return services;
    }
}

namespace TotsToTops.Application.Services;

using TotsToTops.Application.Dtos;
using TotsToTops.Domain.Enums;

public interface IAdminCurriculumService
{
    Task<IReadOnlyList<BoardDto>> GetBoardsAsync(CancellationToken ct);
    Task<BoardDto> GetBoardAsync(Guid id, CancellationToken ct);
    Task<BoardDto> CreateBoardAsync(CreateBoardRequest request, CancellationToken ct);
    Task<BoardDto> UpdateBoardAsync(Guid id, UpdateBoardRequest request, CancellationToken ct);
    Task DeleteBoardAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<ClassLevelDto>> GetClassLevelsAsync(CancellationToken ct);
    Task<ClassLevelDto> GetClassLevelAsync(Guid id, CancellationToken ct);
    Task<ClassLevelDto> CreateClassLevelAsync(CreateClassLevelRequest request, CancellationToken ct);
    Task<ClassLevelDto> UpdateClassLevelAsync(Guid id, UpdateClassLevelRequest request, CancellationToken ct);
    Task DeleteClassLevelAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<SubjectDto>> GetSubjectsAsync(Guid? boardId, Guid? classLevelId, CancellationToken ct);
    Task<SubjectDto> GetSubjectAsync(Guid id, CancellationToken ct);
    Task<SubjectDto> CreateSubjectAsync(CreateSubjectRequest request, CancellationToken ct);
    Task<SubjectDto> UpdateSubjectAsync(Guid id, UpdateSubjectRequest request, CancellationToken ct);
    Task DeleteSubjectAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<SkillTagDto>> GetSkillTagsAsync(Guid? subjectId, CancellationToken ct);
    Task<SkillTagDto> GetSkillTagAsync(Guid id, CancellationToken ct);
    Task<SkillTagDto> CreateSkillTagAsync(CreateSkillTagRequest request, CancellationToken ct);
    Task<SkillTagDto> UpdateSkillTagAsync(Guid id, UpdateSkillTagRequest request, CancellationToken ct);
    Task DeleteSkillTagAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<QuestionSetDto>> GetQuestionSetsAsync(Guid? subjectId, QuestionSetType? type, EntityStatus? status, CancellationToken ct);
    Task<QuestionSetDto> GetQuestionSetAsync(Guid id, CancellationToken ct);
    Task<QuestionSetDto> CreateQuestionSetAsync(CreateQuestionSetRequest request, CancellationToken ct);
    Task<QuestionSetDto> UpdateQuestionSetAsync(Guid id, UpdateQuestionSetRequest request, CancellationToken ct);
    Task DeleteQuestionSetAsync(Guid id, CancellationToken ct);
    Task<QuestionSetDto> PublishQuestionSetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<QuestionSetAssignmentDto>> GetQuestionSetAssignmentsAsync(Guid questionSetId, CancellationToken ct);
    Task<IReadOnlyList<QuestionSetAssignmentDto>> AssignQuestionSetStudentsAsync(Guid questionSetId, AssignQuestionSetStudentsRequest request, CancellationToken ct);

    Task<IReadOnlyList<QuestionDto>> GetQuestionsAsync(Guid? questionSetId, Guid? skillTagId, CancellationToken ct);
    Task<QuestionDto> GetQuestionAsync(Guid id, CancellationToken ct);
    Task<QuestionDto> CreateQuestionAsync(CreateQuestionRequest request, CancellationToken ct);
    Task<QuestionDto> UpdateQuestionAsync(Guid id, UpdateQuestionRequest request, CancellationToken ct);
    Task DeleteQuestionAsync(Guid id, CancellationToken ct);
    Task<BulkImportResult> BulkImportAsync(BulkImportRequest request, CancellationToken ct);

    Task<IReadOnlyList<WorkflowGraphDto>> GetWorkflowsAsync(Guid? subjectId, CancellationToken ct);
    Task<WorkflowGraphDto> GetWorkflowAsync(Guid id, CancellationToken ct);
    Task<WorkflowGraphDto> CreateWorkflowAsync(CreateWorkflowRequest request, CancellationToken ct);
    Task<WorkflowGraphDto> UpdateWorkflowAsync(Guid id, UpdateWorkflowRequest request, CancellationToken ct);
    Task<WorkflowGraphDto> PublishWorkflowAsync(Guid id, CancellationToken ct);
}

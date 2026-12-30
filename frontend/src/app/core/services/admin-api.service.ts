import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  BoardDto,
  BulkImportRequest,
  BulkImportResult,
  ClassLevelDto,
  CreateBoardRequest,
  CreateClassLevelRequest,
  CreateQuestionRequest,
  CreateQuestionSetRequest,
  CreateSkillTagRequest,
  CreateStudentRequest,
  CreateStudentResultDto,
  CreateSubjectRequest,
  CreateWorkflowRequest,
  EntityStatus,
  QuestionDto,
  QuestionSetAssignmentDto,
  QuestionSetDto,
  QuestionSetType,
  ResetStudentPasswordRequest,
  ResetStudentPasswordResultDto,
  SkillTagDto,
  StudentDto,
  SubjectDto,
  UpdateBoardRequest,
  UpdateClassLevelRequest,
  UpdateQuestionRequest,
  UpdateQuestionSetRequest,
  UpdateSkillTagRequest,
  UpdateStudentByAdminRequest,
  UpdateSubjectRequest,
  UpdateWorkflowRequest,
  WorkflowGraphDto,
} from '../models/application-dtos';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api';

  getBoards() {
    return this.http.get<BoardDto[]>(`${this.baseUrl}/boards`);
  }
  createBoard(request: CreateBoardRequest) {
    return this.http.post<BoardDto>(`${this.baseUrl}/boards`, request);
  }
  updateBoard(id: string, request: UpdateBoardRequest) {
    return this.http.put<BoardDto>(`${this.baseUrl}/boards/${id}`, request);
  }
  deleteBoard(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/boards/${id}`);
  }

  getClasses() {
    return this.http.get<ClassLevelDto[]>(`${this.baseUrl}/classes`);
  }
  createClass(request: CreateClassLevelRequest) {
    return this.http.post<ClassLevelDto>(`${this.baseUrl}/classes`, request);
  }
  updateClass(id: string, request: UpdateClassLevelRequest) {
    return this.http.put<ClassLevelDto>(`${this.baseUrl}/classes/${id}`, request);
  }
  deleteClass(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/classes/${id}`);
  }

  getSubjects(boardId?: string, classLevelId?: string) {
    let params = new HttpParams();
    if (boardId) params = params.set('boardId', boardId);
    if (classLevelId) params = params.set('classLevelId', classLevelId);
    return this.http.get<SubjectDto[]>(`${this.baseUrl}/subjects`, { params });
  }
  createSubject(request: CreateSubjectRequest) {
    return this.http.post<SubjectDto>(`${this.baseUrl}/subjects`, request);
  }
  updateSubject(id: string, request: UpdateSubjectRequest) {
    return this.http.put<SubjectDto>(`${this.baseUrl}/subjects/${id}`, request);
  }
  deleteSubject(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/subjects/${id}`);
  }

  getSkillTags(subjectId?: string) {
    let params = new HttpParams();
    if (subjectId) params = params.set('subjectId', subjectId);
    return this.http.get<SkillTagDto[]>(`${this.baseUrl}/skill-tags`, { params });
  }
  createSkillTag(request: CreateSkillTagRequest) {
    return this.http.post<SkillTagDto>(`${this.baseUrl}/skill-tags`, request);
  }
  updateSkillTag(id: string, request: UpdateSkillTagRequest) {
    return this.http.put<SkillTagDto>(`${this.baseUrl}/skill-tags/${id}`, request);
  }
  deleteSkillTag(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/skill-tags/${id}`);
  }

  getQuestionSets(subjectId?: string, type?: QuestionSetType, status?: EntityStatus) {
    let params = new HttpParams();
    if (subjectId) params = params.set('subjectId', subjectId);
    if (type !== undefined) params = params.set('type', type);
    if (status !== undefined) params = params.set('status', status);
    return this.http.get<QuestionSetDto[]>(`${this.baseUrl}/question-sets`, { params });
  }
  createQuestionSet(request: CreateQuestionSetRequest) {
    return this.http.post<QuestionSetDto>(`${this.baseUrl}/question-sets`, request);
  }
  updateQuestionSet(id: string, request: UpdateQuestionSetRequest) {
    return this.http.put<QuestionSetDto>(`${this.baseUrl}/question-sets/${id}`, request);
  }
  publishQuestionSet(id: string) {
    return this.http.post<QuestionSetDto>(`${this.baseUrl}/question-sets/${id}/publish`, {});
  }
  deleteQuestionSet(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/question-sets/${id}`);
  }
  getQuestionSetAssignments(questionSetId: string) {
    return this.http.get<QuestionSetAssignmentDto[]>(`${this.baseUrl}/question-sets/${questionSetId}/assignments`);
  }
  assignQuestionSetStudents(questionSetId: string, studentIds: string[]) {
    return this.http.put<QuestionSetAssignmentDto[]>(
      `${this.baseUrl}/question-sets/${questionSetId}/assignments`,
      { studentIds },
    );
  }

  getQuestions(questionSetId?: string, skillTagId?: string) {
    let params = new HttpParams();
    if (questionSetId) params = params.set('questionSetId', questionSetId);
    if (skillTagId) params = params.set('skillTagId', skillTagId);
    return this.http.get<QuestionDto[]>(`${this.baseUrl}/questions`, { params });
  }
  createQuestion(request: CreateQuestionRequest) {
    return this.http.post<QuestionDto>(`${this.baseUrl}/questions`, request);
  }
  updateQuestion(id: string, request: UpdateQuestionRequest) {
    return this.http.put<QuestionDto>(`${this.baseUrl}/questions/${id}`, request);
  }
  deleteQuestion(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/questions/${id}`);
  }

  importQuestions(request: BulkImportRequest) {
    return this.http.post<BulkImportResult>(`${this.baseUrl}/questions/bulk-import`, request);
  }
  importQuestionsCsv(questionSetId: string, csv: string) {
    const params = new HttpParams().set('questionSetId', questionSetId);
    return this.http.post<BulkImportResult>(`${this.baseUrl}/questions/bulk-import`, csv, {
      params,
      headers: { 'Content-Type': 'text/csv' },
    });
  }

  getWorkflows(subjectId?: string) {
    let params = new HttpParams();
    if (subjectId) params = params.set('subjectId', subjectId);
    return this.http.get<WorkflowGraphDto[]>(`${this.baseUrl}/workflows`, { params });
  }
  createWorkflow(request: CreateWorkflowRequest) {
    return this.http.post<WorkflowGraphDto>(`${this.baseUrl}/workflows`, request);
  }
  updateWorkflow(id: string, request: UpdateWorkflowRequest) {
    return this.http.put<WorkflowGraphDto>(`${this.baseUrl}/workflows/${id}`, request);
  }
  publishWorkflow(id: string) {
    return this.http.post<WorkflowGraphDto>(`${this.baseUrl}/workflows/${id}/publish`, {});
  }

  getStudents(search?: string) {
    let params = new HttpParams();
    if (search?.trim()) params = params.set('search', search.trim());
    return this.http.get<StudentDto[]>(`${this.baseUrl}/admin/students`, { params });
  }
  createStudent(request: CreateStudentRequest) {
    return this.http.post<CreateStudentResultDto>(`${this.baseUrl}/admin/students`, request);
  }
  updateStudent(id: string, request: UpdateStudentByAdminRequest) {
    return this.http.put<StudentDto>(`${this.baseUrl}/admin/students/${id}`, request);
  }
  resetStudentPassword(id: string, request: ResetStudentPasswordRequest) {
    return this.http.post<ResetStudentPasswordResultDto>(
      `${this.baseUrl}/admin/students/${id}/reset-password`,
      request,
    );
  }
  deleteStudent(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/admin/students/${id}`);
  }
}

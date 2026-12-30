import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  AttemptAttachmentDto,
  AttemptResultDto,
  BoardDto,
  ClassLevelDto,
  StudentAnalyticsSummaryDto,
  StudentAttemptSummaryDto,
  StudentCatalogItemDto,
  StudentSurveyDto,
  SubjectDto,
  SubmitStudentAttemptRequest,
} from '../models/application-dtos';

@Injectable({ providedIn: 'root' })
export class StudentApiService {
  private readonly http = inject(HttpClient);

  getBoards() {
    return this.http.get<BoardDto[]>('/api/boards');
  }

  getClasses() {
    return this.http.get<ClassLevelDto[]>('/api/classes');
  }

  getSubjects(boardId?: string, classLevelId?: string) {
    let params = new HttpParams();
    if (boardId) params = params.set('boardId', boardId);
    if (classLevelId) params = params.set('classLevelId', classLevelId);
    return this.http.get<SubjectDto[]>('/api/subjects', { params });
  }

  getCatalog(filters?: { boardId?: string; classLevelId?: string; subjectId?: string; studentId?: string }) {
    let params = new HttpParams();
    if (filters?.boardId) params = params.set('boardId', filters.boardId);
    if (filters?.classLevelId) params = params.set('classLevelId', filters.classLevelId);
    if (filters?.subjectId) params = params.set('subjectId', filters.subjectId);
    if (filters?.studentId) params = params.set('studentId', filters.studentId);
    return this.http.get<StudentCatalogItemDto[]>('/api/student/catalog', { params });
  }

  getSurvey(questionSetId: string, studentId?: string) {
    let params = new HttpParams();
    if (studentId) params = params.set('studentId', studentId);
    return this.http.get<StudentSurveyDto>(`/api/student/sets/${questionSetId}/survey`, { params });
  }

  submitAttempt(request: SubmitStudentAttemptRequest) {
    return this.http.post<AttemptResultDto>('/api/student/attempts', request);
  }

  getAttempt(attemptId: string) {
    return this.http.get<AttemptResultDto>(`/api/student/attempts/${attemptId}`);
  }

  getStudentAttempts(studentId: string) {
    return this.http.get<StudentAttemptSummaryDto[]>(`/api/student/${studentId}/attempts`);
  }

  uploadAttachment(attemptId: string, file: File, questionId?: string | null) {
    const formData = new FormData();
    formData.append('file', file, file.name);
    if (questionId) formData.append('questionId', questionId);
    return this.http.post<AttemptAttachmentDto>(`/api/student/attempts/${attemptId}/attachments`, formData);
  }

  getAttachments(attemptId: string) {
    return this.http.get<AttemptAttachmentDto[]>(`/api/student/attempts/${attemptId}/attachments`);
  }

  deleteAttachment(attemptId: string, attachmentId: string) {
    return this.http.delete<void>(`/api/student/attempts/${attemptId}/attachments/${attachmentId}`);
  }

  getAnalytics(studentId: string) {
    return this.http.get<StudentAnalyticsSummaryDto>(`/api/analytics/student/${studentId}/summary`);
  }
}

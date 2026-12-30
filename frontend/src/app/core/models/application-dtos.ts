export type JsonValue = string | number | boolean | null | JsonValue[] | JsonObject;
export interface JsonObject {
  [key: string]: JsonValue;
}

export enum EntityStatus {
  Draft = 0,
  Published = 1,
  Archived = 2,
}

export enum DifficultyLevel {
  Easy = 0,
  Medium = 1,
  Hard = 2,
}

export enum QuestionSetType {
  Main = 0,
  Booster = 1,
}

export enum AnswerFlag {
  Normal = 0,
  LikelyGuessed = 1,
  NeedsConceptualHelp = 2,
}

export enum QuestionType {
  MultipleChoice = 0,
  Theoretical = 1,
}

export interface BoardDto {
  id: string;
  code: string;
  name: string;
  description: string | null;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateBoardRequest {
  code: string;
  name: string;
  description: string | null;
}
export interface UpdateBoardRequest extends CreateBoardRequest {
  status: EntityStatus;
}

export interface ClassLevelDto {
  id: string;
  name: string;
  grade: number;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateClassLevelRequest {
  name: string;
  grade: number;
}
export interface UpdateClassLevelRequest extends CreateClassLevelRequest {
  status: EntityStatus;
}

export interface SubjectDto {
  id: string;
  boardId: string;
  classLevelId: string;
  code: string;
  name: string;
  description: string | null;
  displayOrder: number;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateSubjectRequest {
  boardId: string;
  classLevelId: string;
  code: string;
  name: string;
  description: string | null;
  displayOrder: number;
}
export interface UpdateSubjectRequest extends CreateSubjectRequest {
  status: EntityStatus;
}

export interface SkillTagDto {
  id: string;
  subjectId: string;
  code: string;
  name: string;
  description: string | null;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateSkillTagRequest {
  subjectId: string;
  code: string;
  name: string;
  description: string | null;
}
export interface UpdateSkillTagRequest extends CreateSkillTagRequest {
  status: EntityStatus;
}

export interface QuestionSetDto {
  id: string;
  subjectId: string;
  title: string;
  description: string | null;
  difficulty: DifficultyLevel;
  type: QuestionSetType;
  surveyJsSchema: JsonValue | null;
  timeLimitMinutes: number | null;
  passingThresholdPercent: number;
  allowsFileUpload: boolean;
  status: EntityStatus;
  questionCount: number;
  assignedStudentCount: number;
  createdAt: string;
  updatedAt: string | null;
}

export interface QuestionSetAssignmentDto {
  id: string;
  questionSetId: string;
  questionSetTitle: string;
  studentId: string;
  studentFullName: string;
  studentUsername: string;
  studentEmail: string;
  boardName: string | null;
  className: string | null;
  assignedAt: string;
}

export interface AssignQuestionSetStudentsRequest {
  studentIds: string[];
}
export interface CreateQuestionSetRequest {
  subjectId: string;
  title: string;
  description: string | null;
  difficulty: DifficultyLevel;
  type: QuestionSetType;
  surveyJsSchema: JsonValue | null;
  timeLimitMinutes: number | null;
  passingThresholdPercent: number;
  allowsFileUpload: boolean;
}
export interface UpdateQuestionSetRequest extends CreateQuestionSetRequest {
  status: EntityStatus;
}

export interface QuestionOptionDto {
  value: string;
  text: string;
}
export interface QuestionDto {
  id: string;
  questionSetId: string;
  skillTagId: string;
  promptText: string;
  imageUrl: string | null;
  audioUrl: string | null;
  surveyJsQuestion: JsonValue;
  hintText: string | null;
  explanationText: string | null;
  options: QuestionOptionDto[];
  correctAnswer: JsonValue;
  difficulty: DifficultyLevel;
  type: QuestionType;
  displayOrder: number;
  points: number;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateQuestionRequest {
  questionSetId: string;
  skillTagId: string;
  promptText: string;
  imageUrl: string | null;
  audioUrl: string | null;
  surveyJsQuestion: JsonValue | null;
  hintText: string | null;
  explanationText: string | null;
  options: QuestionOptionDto[];
  correctAnswer: JsonValue;
  difficulty: DifficultyLevel;
  type: QuestionType;
  displayOrder: number;
  points: number;
}
export interface UpdateQuestionRequest extends CreateQuestionRequest {
  status: EntityStatus;
}

export interface BulkImportQuestionItem {
  promptText: string;
  skillTagCode: string;
  skillTagName: string | null;
  options: QuestionOptionDto[];
  correctAnswer: JsonValue;
  hintText: string | null;
  explanationText: string | null;
  imageUrl: string | null;
  audioUrl: string | null;
  difficulty: DifficultyLevel;
  type?: QuestionType;
  displayOrder: number;
  points: number;
}
export interface BulkImportRequest {
  questionSetId: string;
  items: BulkImportQuestionItem[];
}
export interface BulkImportResult {
  questionSetId: string;
  createdQuestions: number;
  createdSkillTags: number;
  questionIds: string[];
}

export interface WorkflowGraphDto {
  id: string;
  boardId: string;
  classLevelId: string;
  subjectId: string;
  title: string;
  description: string | null;
  nodes: JsonValue;
  edges: JsonValue;
  version: number;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}
export interface CreateWorkflowRequest {
  boardId: string;
  classLevelId: string;
  subjectId: string;
  title: string;
  description: string | null;
  nodes: JsonValue;
  edges: JsonValue;
}
export interface UpdateWorkflowRequest extends CreateWorkflowRequest {
  status: EntityStatus;
}

export interface StudentCatalogItemDto {
  id: string;
  title: string;
  description: string | null;
  difficulty: DifficultyLevel;
  type: QuestionSetType;
  timeLimitMinutes: number | null;
  passingThresholdPercent: number;
  questionCount: number;
  objectiveQuestionCount: number;
  theoreticalQuestionCount: number;
  allowsFileUpload: boolean;
  boardId: string;
  boardCode: string;
  boardName: string;
  classLevelId: string;
  className: string;
  grade: number;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
}
export interface StudentSurveyQuestionDto {
  id: string;
  skillTagId: string;
  skillTagCode: string;
  skillTagName: string;
  hintText: string | null;
  surveyElementName: string;
  type: QuestionType;
  promptText: string;
  points: number;
  displayOrder: number;
  imageUrl: string | null;
  audioUrl: string | null;
}
export interface StudentSurveyDto {
  questionSetId: string;
  title: string;
  description: string | null;
  timeLimitMinutes: number | null;
  passingThresholdPercent: number;
  allowsFileUpload: boolean;
  hasTheoreticalQuestions: boolean;
  objectiveQuestionCount: number;
  theoreticalQuestionCount: number;
  survey: JsonValue;
  questions: StudentSurveyQuestionDto[];
  boardId: string;
  boardCode: string;
  boardName: string;
  classLevelId: string;
  className: string;
  grade: number;
  subjectId: string;
  subjectCode: string;
  subjectName: string;
}
export interface StudentAnswerSubmissionDto {
  questionId: string;
  answer: JsonValue;
  timeSpentMs: number;
  hintUsed: boolean;
}
export interface SubmitStudentAttemptRequest {
  studentId: string;
  studentDisplayName: string | null;
  questionSetId: string;
  answers: StudentAnswerSubmissionDto[];
}
export interface AttemptAttachmentDto {
  id: string;
  studentAttemptId: string;
  questionId: string | null;
  questionPrompt: string | null;
  originalFileName: string;
  contentType: string;
  fileSizeBytes: number;
  uploadedAt: string;
  downloadUrl: string;
}
export interface SkillMasteryDto {
  skillTagId: string;
  skillTagCode: string;
  skillTagName: string;
  correctCount: number;
  questionCount: number;
  missCount: number;
  accuracyPercent: number;
  averageTimeSpentMs: number;
}
export interface AttemptAnswerResultDto {
  questionId: string;
  questionType: QuestionType;
  isCorrect: boolean;
  requiresManualReview: boolean;
  timeSpentMs: number;
  hintUsed: boolean;
  flag: AnswerFlag;
  promptText: string;
  explanation: string | null;
  submittedAnswer: JsonValue;
  correctAnswer: JsonValue;
}
export interface AttemptResultDto {
  attemptId: string;
  studentId: string;
  studentDisplayName: string | null;
  questionSetId: string;
  questionSetTitle: string;
  subjectName: string;
  className: string;
  boardName: string;
  allowsFileUpload: boolean;
  requiresManualReview: boolean;
  pendingReviewCount: number;
  autoGradedQuestionCount: number;
  theoreticalQuestionCount: number;
  scorePercent: number;
  isPassed: boolean;
  earnedPoints: number;
  totalPoints: number;
  averageTimePerQuestionMs: number;
  completedAt: string;
  masteryBreakdown: SkillMasteryDto[];
  answers: AttemptAnswerResultDto[];
  attachments: AttemptAttachmentDto[];
  recommendedNextNodeId: string | null;
  recommendation: string | null;
  recommendedQuestionSetId: string | null;
}
export interface StudentAttemptSummaryDto {
  attemptId: string;
  questionSetId: string;
  questionSetTitle: string;
  subjectName: string;
  className: string;
  boardName: string;
  scorePercent: number;
  isPassed: boolean | null;
  requiresManualReview: boolean;
  pendingReviewCount: number;
  attachmentCount: number;
  completedAt: string;
}
export interface WorksheetQuestionDto {
  subjectName: string;
  skillTagName: string;
  promptText: string;
  correctAnswer: JsonValue;
  explanation: string | null;
  hint: string | null;
}
export interface StudentSkillSummaryDto {
  subjectId: string;
  subjectName: string;
  skillTagId: string;
  skillTagCode: string;
  skillTagName: string;
  correctCount: number;
  questionCount: number;
  missCount: number;
  accuracyPercent: number;
  averageTimeSpentMs: number;
}
export interface StudentAnalyticsSummaryDto {
  studentId: string;
  generatedAt: string;
  attemptCount: number;
  overallAccuracyPercent: number;
  masteryMatrix: StudentSkillSummaryDto[];
  strengths: StudentSkillSummaryDto[];
  weakAreas: StudentSkillSummaryDto[];
  printableWorksheet: WorksheetQuestionDto[];
}

export enum Gender {
  Unspecified = 0,
  Male = 1,
  Female = 2,
  Other = 3,
  PreferNotToSay = 4,
}

export interface StudentDto {
  id: string;
  fullName: string;
  email: string;
  username: string;
  boardId: string | null;
  boardName: string | null;
  classLevelId: string | null;
  className: string | null;
  phoneNumber: string | null;
  gender: Gender;
  dateOfBirth: string | null;
  parentName: string | null;
  address: string | null;
  isActive: boolean;
  mustChangePassword: boolean;
  onboardingCompleted: boolean;
  passwordChangedAt: string | null;
  lastLoginAt: string | null;
  credentialsSentAt: string | null;
  credentialsDeliveryStatus: string | null;
  status: EntityStatus;
  createdAt: string;
  updatedAt: string | null;
}

export interface CreateStudentRequest {
  fullName: string;
  email: string;
  username?: string | null;
  password?: string | null;
  boardId?: string | null;
  classLevelId?: string | null;
  sendEmail: boolean;
}

export interface CreateStudentResultDto {
  student: StudentDto;
  username: string;
  temporaryPassword: string;
  emailSent: boolean;
  emailStatus: string;
}

export interface UpdateStudentByAdminRequest {
  fullName: string;
  email: string;
  boardId?: string | null;
  classLevelId?: string | null;
  isActive: boolean;
}

export interface ResetStudentPasswordRequest {
  newPassword?: string | null;
  sendEmail: boolean;
}

export interface ResetStudentPasswordResultDto {
  studentId: string;
  username: string;
  temporaryPassword: string;
  emailSent: boolean;
  emailStatus: string;
}

export interface StudentLoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface StudentLoginResponse {
  accessToken: string;
  expiresAt: string;
  student: StudentDto;
}

export interface CompleteFirstLoginRequest {
  currentPassword: string;
  newPassword: string;
  confirmNewPassword: string;
  phoneNumber: string;
  gender: Gender;
  dateOfBirth?: string | null;
  parentName?: string | null;
  address?: string | null;
}

export interface UpdateStudentProfileRequest {
  phoneNumber: string;
  gender: Gender;
  dateOfBirth?: string | null;
  parentName?: string | null;
  address?: string | null;
}

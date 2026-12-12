import { apiRequest } from './client';
import type {
  BranchDto,
  BranchDueReportDto,
  CourseDto,
  CreateBranchRequest,
  CreateProgramRequest,
  DailyCollectionReportDto,
  EnrollStudentRequest,
  PaymentDto,
  ProgramDto,
  ReversePaymentRequest,
  StudentLedgerDto,
  StudentSummaryDto,
  TakePaymentRequest,
  UpdateCourseFeeRequest,
} from './types';

export const ledgerApi = {
  getBranches: () => apiRequest<BranchDto[]>('/branches'),

  createBranch: (body: CreateBranchRequest) =>
    apiRequest<BranchDto>('/branches', { method: 'POST', body }),

  getPrograms: () => apiRequest<ProgramDto[]>('/programs'),

  createProgram: (body: CreateProgramRequest) =>
    apiRequest<ProgramDto>('/programs', { method: 'POST', body }),

  updateCourseFee: (courseId: string, body: UpdateCourseFeeRequest) =>
    apiRequest<CourseDto>(`/courses/${courseId}`, { method: 'PATCH', body }),

  getStudents: (params?: { search?: string; branchId?: string }) => {
    const qs = new URLSearchParams();
    if (params?.search?.trim()) qs.set('search', params.search.trim());
    if (params?.branchId) qs.set('branchId', params.branchId);
    const query = qs.toString();
    return apiRequest<StudentSummaryDto[]>(`/students${query ? `?${query}` : ''}`);
  },

  enrollStudent: (body: EnrollStudentRequest) =>
    apiRequest<StudentLedgerDto>('/students', { method: 'POST', body }),

  getStudentLedger: (studentId: string) =>
    apiRequest<StudentLedgerDto>(`/students/${studentId}`),

  takePayment: (studentId: string, body: TakePaymentRequest, idempotencyKey: string) =>
    apiRequest<PaymentDto>(`/students/${studentId}/payments`, {
      method: 'POST',
      body,
      idempotencyKey,
    }),

  reversePayment: (paymentId: string, body: ReversePaymentRequest, idempotencyKey: string) =>
    apiRequest<PaymentDto>(`/payments/${paymentId}/reversal`, {
      method: 'POST',
      body,
      idempotencyKey,
    }),

  getDailyCollections: (branchId: string, date: string) =>
    apiRequest<DailyCollectionReportDto>(
      `/branches/${branchId}/collections?date=${encodeURIComponent(date)}`,
    ),

  getBranchDueReport: (branchId: string) =>
    apiRequest<BranchDueReportDto>(`/branches/${branchId}/due-report`),
};

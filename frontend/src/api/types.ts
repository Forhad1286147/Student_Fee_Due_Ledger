export interface BranchDto {
  id: string;
  name: string;
  branchCode: string;
  address: string | null;
  createdAt: string;
}

export interface CreateBranchRequest {
  name: string;
  branchCode?: string | null;
  address?: string | null;
}

export interface CourseDto {
  id: string;
  programId: string;
  name: string;
  fee: number;
  createdAt: string;
  updatedAt: string | null;
}

export interface ProgramDto {
  id: string;
  name: string;
  description: string | null;
  courses: CourseDto[];
  createdAt: string;
}

export interface CreateCourseItemRequest {
  name: string;
  fee: number;
}

export interface CreateProgramRequest {
  name: string;
  description?: string | null;
  courses: CreateCourseItemRequest[];
}

export interface UpdateCourseFeeRequest {
  fee: number;
}

export interface EnrollStudentRequest {
  name: string;
  mobile: string;
  branchId: string;
  programId: string;
  courseIds: string[];
  discountPercent: number;
}

export interface EnrollmentCourseDto {
  courseId: string;
  courseName: string;
  fee: number;
}

export interface ReversalDto {
  id: string;
  paymentId: string;
  reason: string;
  reversedAt: string;
}

export interface PaymentDto {
  id: string;
  studentId: string;
  branchId: string;
  branchName: string;
  branchCode: string;
  amount: number;
  receiptNumber: string;
  receivedAt: string;
  isReversed: boolean;
  reversal: ReversalDto | null;
  createdAt: string;
}

export interface StudentSummaryDto {
  id: string;
  name: string;
  mobile: string;
  branchId: string;
  branchName: string;
  programId: string;
  programName: string;
  totalPayable: number;
  totalPaid: number;
  due: number;
  createdAt: string;
}

export interface StudentLedgerDto {
  id: string;
  name: string;
  mobile: string;
  branchId: string;
  branchName: string;
  programId: string;
  programName: string;
  courses: EnrollmentCourseDto[];
  totalFee: number;
  discountPercent: number;
  totalDiscount: number;
  totalPayable: number;
  totalPaid: number;
  due: number;
  payments: PaymentDto[];
  createdAt: string;
}

export interface TakePaymentRequest {
  branchId: string;
  amount: number;
  receivedAt?: string | null;
}

export interface ReversePaymentRequest {
  reason: string;
}

export interface CollectionPaymentItemDto {
  paymentId: string;
  receiptNumber: string;
  studentId: string;
  studentName: string;
  studentMobile: string;
  amount: number;
  receivedAt: string;
  isReversed: boolean;
}

export interface CollectionReversalItemDto {
  reversalId: string;
  paymentId: string;
  receiptNumber: string;
  studentId: string;
  studentName: string;
  amount: number;
  reason: string;
  reversedAt: string;
  originalReceivedAt: string;
}

export interface DailyCollectionReportDto {
  branchId: string;
  branchName: string;
  branchCode: string;
  date: string;
  totalCollected: number;
  totalReversed: number;
  netCollection: number;
  payments: CollectionPaymentItemDto[];
  reversals: CollectionReversalItemDto[];
}

export interface ProgramDueBreakdownDto {
  programId: string;
  programName: string;
  studentCount: number;
  totalPayable: number;
  totalPaid: number;
  totalDue: number;
}

export interface BranchDueReportDto {
  branchId: string;
  branchName: string;
  branchCode: string;
  totalStudents: number;
  totalPayable: number;
  totalPaid: number;
  totalDue: number;
  programs: ProgramDueBreakdownDto[];
}

export interface ApiErrorPayload {
  status?: number;
  code?: string;
  message?: string;
  errors?: Record<string, string[]>;
}

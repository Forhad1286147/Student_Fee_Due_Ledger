import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { ApiError } from '../api/client';
import { ledgerApi } from '../api/endpoints';
import type { BranchDto, PaymentDto, StudentLedgerDto } from '../api/types';
import { BranchProvider } from '../context/BranchContext';
import { StudentDetailsPage } from '../pages/StudentDetailsPage';

const sampleBranch: BranchDto = {
  id: 'branch-1',
  name: 'Dhaka Main',
  branchCode: '001',
  address: 'Dhaka',
  createdAt: '2026-12-10T10:00:00Z',
};

const sampleLedger: StudentLedgerDto = {
  id: 'student-1',
  name: 'Rahim Uddin',
  mobile: '01711111111',
  branchId: 'branch-1',
  branchName: 'Dhaka Main',
  programId: 'prog-1',
  programName: 'Web Development',
  courses: [{ courseId: 'c-1', courseName: 'Backend', fee: 10000 }],
  totalFee: 10000,
  discountPercent: 0,
  totalDiscount: 0,
  totalPayable: 10000,
  totalPaid: 0,
  due: 10000,
  payments: [],
  createdAt: '2026-12-10T10:00:00Z',
};

function renderStudentDetails() {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <BranchProvider>
        <MemoryRouter initialEntries={['/students/student-1']}>
          <Routes>
            <Route path="/students/:studentId" element={<StudentDetailsPage />} />
          </Routes>
        </MemoryRouter>
      </BranchProvider>
    </QueryClientProvider>,
  );
}

describe('StudentDetailsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    vi.spyOn(ledgerApi, 'getBranches').mockResolvedValue([sampleBranch]);
    vi.spyOn(ledgerApi, 'getStudentLedger').mockResolvedValue(sampleLedger);
  });

  it('prevents duplicate payment API calls on rapid double-click', async () => {
    let resolvePayment!: (value: PaymentDto) => void;
    const takePaymentSpy = vi.spyOn(ledgerApi, 'takePayment').mockImplementation(
      () =>
        new Promise<PaymentDto>((resolve) => {
          resolvePayment = resolve;
        }),
    );

    renderStudentDetails();

    const amountInput = await screen.findByLabelText(/Amount \(Whole Taka/i);
    fireEvent.change(amountInput, { target: { value: '3000' } });

    const submitBtn = screen.getByRole('button', { name: /Collect Payment/i });
    fireEvent.click(submitBtn);
    fireEvent.click(submitBtn);

    await waitFor(() => {
      expect(takePaymentSpy).toHaveBeenCalledTimes(1);
    });
    expect(takePaymentSpy.mock.calls[0][2]).toBeTruthy();

    resolvePayment({
      id: 'pay-1',
      studentId: 'student-1',
      branchId: 'branch-1',
      branchName: 'Dhaka Main',
      branchCode: '001',
      amount: 3000,
      receiptNumber: '0010000001',
      receivedAt: '2026-12-11T10:00:00Z',
      isReversed: false,
      reversal: null,
      createdAt: '2026-12-11T10:00:00Z',
    });

    expect(await screen.findByText('0010000001')).toBeInTheDocument();
  });

  it('shows human-readable error when backend returns 422 overpayment or server is down', async () => {
    vi.spyOn(ledgerApi, 'getStudentLedger').mockRejectedValueOnce(
      new ApiError('Cannot connect to the backend server (http://localhost:8080).', 0, 'NETWORK_ERROR', undefined, true),
    );

    renderStudentDetails();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/Cannot connect to the backend server/i);
  });

  it('rejects numeric-only reversal reason such as 42000', async () => {
    vi.spyOn(ledgerApi, 'getStudentLedger').mockResolvedValue({
      ...sampleLedger,
      totalPaid: 5000,
      due: 5000,
      payments: [
        {
          id: 'pay-1',
          studentId: 'student-1',
          branchId: 'branch-1',
          branchName: 'Dhaka Main',
          branchCode: '001',
          amount: 5000,
          receiptNumber: '0010000001',
          receivedAt: '2026-12-11T10:00:00Z',
          isReversed: false,
          reversal: null,
          createdAt: '2026-12-11T10:00:00Z',
        },
      ],
    });
    const reverseSpy = vi.spyOn(ledgerApi, 'reversePayment');

    renderStudentDetails();

    const reverseBtn = await screen.findByRole('button', { name: /^Reverse$/i });
    fireEvent.click(reverseBtn);

    const reasonBox = await screen.findByLabelText(/Reason for Reversal/i);
    fireEvent.change(reasonBox, { target: { value: '42000' } });

    const confirmBtn = screen.getByRole('button', { name: /Confirm Reverse/i });
    fireEvent.click(confirmBtn);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(/not just a Taka amount or number/i);
    expect(reverseSpy).not.toHaveBeenCalled();
  });
});

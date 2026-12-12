import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  ArrowLeft,
  Banknote,
  CheckCircle2,
  Receipt,
  RotateCcw,
  X,
} from 'lucide-react';
import { useRef, useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ledgerApi } from '../api/endpoints';
import type { PaymentDto } from '../api/types';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import {
  dhakaDateTimeLocalToUtcIso,
  formatDhakaDateTime,
  toDhakaDateTimeLocalInput,
} from '../utils/dhakaTime';
import { formatTaka } from '../utils/formatters';

export function StudentDetailsPage() {
  const { studentId = '' } = useParams();
  const queryClient = useQueryClient();
  const { selectedBranch } = useBranchContext();

  // Take Payment state
  const [amountInput, setAmountInput] = useState('');
  const [receivedAtInput, setReceivedAtInput] = useState('');
  const [paymentFormError, setPaymentFormError] = useState<string | null>(null);
  const [lastPayment, setLastPayment] = useState<PaymentDto | null>(null);

  // Synchronous double-click lock + stable Idempotency-Key per submission attempt
  const paymentLockRef = useRef(false);
  const paymentIdempotencyKeyRef = useRef<string>(crypto.randomUUID());

  // Reversal modal state
  const [reversingPayment, setReversingPayment] = useState<PaymentDto | null>(null);
  const [reversalReason, setReversalReason] = useState('');
  const [reversalFormError, setReversalFormError] = useState<string | null>(null);
  const [reversalSuccess, setReversalSuccess] = useState<string | null>(null);
  const reversalLockRef = useRef(false);
  const reversalIdempotencyKeyRef = useRef<string>(crypto.randomUUID());

  const ledgerQuery = useQuery({
    queryKey: ['student-ledger', studentId],
    queryFn: () => ledgerApi.getStudentLedger(studentId),
    enabled: Boolean(studentId),
  });

  const takePaymentMutation = useMutation({
    mutationFn: (vars: { amount: number; receivedAt?: string | null; idempotencyKey: string }) => {
      if (!selectedBranch) {
        throw new Error('Please select an Active Branch at the top of the page first.');
      }
      return ledgerApi.takePayment(
        studentId,
        {
          branchId: selectedBranch.id,
          amount: vars.amount,
          receivedAt: vars.receivedAt,
        },
        vars.idempotencyKey,
      );
    },
    onSuccess: (created) => {
      setLastPayment(created);
      setAmountInput('');
      setReceivedAtInput('');
      setPaymentFormError(null);
      paymentIdempotencyKeyRef.current = crypto.randomUUID();
      void queryClient.invalidateQueries({ queryKey: ['student-ledger', studentId] });
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      void queryClient.invalidateQueries({ queryKey: ['collections'] });
      void queryClient.invalidateQueries({ queryKey: ['due-report'] });
    },
    onError: (err) => {
      // Rotate idempotency key on non-network domain/validation errors (e.g. 422) so user can fix & resubmit
      if (!(err instanceof Error && err.message.includes('Cannot connect'))) {
        paymentIdempotencyKeyRef.current = crypto.randomUUID();
      }
    },
    onSettled: () => {
      paymentLockRef.current = false;
    },
  });

  const reverseMutation = useMutation({
    mutationFn: (vars: { paymentId: string; reason: string; idempotencyKey: string }) =>
      ledgerApi.reversePayment(vars.paymentId, { reason: vars.reason }, vars.idempotencyKey),
    onSuccess: (updated) => {
      setReversalSuccess(`Receipt #${updated.receiptNumber} (${formatTaka(updated.amount)}) has been reversed.`);
      setReversingPayment(null);
      setReversalReason('');
      setReversalFormError(null);
      reversalIdempotencyKeyRef.current = crypto.randomUUID();
      void queryClient.invalidateQueries({ queryKey: ['student-ledger', studentId] });
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      void queryClient.invalidateQueries({ queryKey: ['collections'] });
      void queryClient.invalidateQueries({ queryKey: ['due-report'] });
    },
    onError: (err) => {
      if (!(err instanceof Error && err.message.includes('Cannot connect'))) {
        reversalIdempotencyKeyRef.current = crypto.randomUUID();
      }
    },
    onSettled: () => {
      reversalLockRef.current = false;
    },
  });

  const handleTakePayment = (e: FormEvent) => {
    e.preventDefault();
    if (paymentLockRef.current || takePaymentMutation.isPending) {
      return;
    }

    setPaymentFormError(null);
    setLastPayment(null);

    if (!selectedBranch) {
      setPaymentFormError('Please select an Active Branch from the top bar before taking payment.');
      return;
    }

    const parsedAmount = Number(amountInput);
    if (!Number.isInteger(parsedAmount) || parsedAmount <= 0) {
      setPaymentFormError('Payment amount must be a whole Taka number greater than 0.');
      return;
    }

    const student = ledgerQuery.data;
    if (student && parsedAmount > student.due) {
      setPaymentFormError(
        `Payment amount (${formatTaka(parsedAmount)}) cannot exceed remaining due (${formatTaka(student.due)}).`,
      );
      return;
    }

    let receivedAtIso: string | null = null;
    if (receivedAtInput.trim()) {
      try {
        receivedAtIso = dhakaDateTimeLocalToUtcIso(receivedAtInput);
      } catch {
        setPaymentFormError('Please enter a valid payment date and time.');
        return;
      }

      if (new Date(receivedAtIso).getTime() > Date.now()) {
        setPaymentFormError('Payment time cannot be in the future.');
        return;
      }
    }

    paymentLockRef.current = true;
    takePaymentMutation.mutate({
      amount: parsedAmount,
      receivedAt: receivedAtIso,
      idempotencyKey: paymentIdempotencyKeyRef.current,
    });
  };

  const openReverseModal = (payment: PaymentDto) => {
    setReversalSuccess(null);
    setReversalFormError(null);
    setReversalReason('');
    reverseMutation.reset();
    reversalIdempotencyKeyRef.current = crypto.randomUUID();
    setReversingPayment(payment);
  };

  const handleConfirmReversal = (e: FormEvent) => {
    e.preventDefault();
    if (!reversingPayment || reversalLockRef.current || reverseMutation.isPending) {
      return;
    }

    setReversalFormError(null);
    const trimmedReason = reversalReason.trim();
    if (!trimmedReason) {
      setReversalFormError('Please enter a reason for reversing this payment.');
      return;
    }

    if (!/\p{L}/u.test(trimmedReason)) {
      setReversalFormError(
        'Please write the reason in words (e.g. "Wrong amount entered"), not just a Taka amount or number.',
      );
      return;
    }

    reversalLockRef.current = true;
    reverseMutation.mutate({
      paymentId: reversingPayment.id,
      reason: trimmedReason,
      idempotencyKey: reversalIdempotencyKeyRef.current,
    });
  };

  if (ledgerQuery.isLoading) {
    return <div className="p-8 text-center text-sm text-slate-500">Loading student ledger...</div>;
  }

  if (ledgerQuery.error) {
    return (
      <div className="space-y-4">
        <Link to="/students" className="inline-flex items-center gap-1.5 text-sm font-medium text-indigo-600 hover:underline">
          <ArrowLeft className="h-4 w-4" />
          Back to Students
        </Link>
        <ErrorAlert error={ledgerQuery.error} onRetry={() => void ledgerQuery.refetch()} />
      </div>
    );
  }

  const student = ledgerQuery.data;
  if (!student) return null;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <Link to="/students" className="inline-flex items-center gap-1.5 text-xs font-medium text-indigo-600 hover:underline mb-1">
            <ArrowLeft className="h-3.5 w-3.5" />
            Back to Student তালিকা
          </Link>
          <h1 className="text-2xl font-bold text-slate-900">{student.name}</h1>
          <p className="text-sm text-slate-600">
            Mobile: <strong>{student.mobile}</strong> · Program: <strong>{student.programName}</strong> · Enrolled at{' '}
            <strong>{student.branchName}</strong> · Admitted {formatDhakaDateTime(student.createdAt)}
          </p>
        </div>
      </div>

      {/* KPI Summary */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-5">
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-xs font-medium text-slate-500">Total Fee</p>
          <p className="mt-1 text-lg font-bold text-slate-900">{formatTaka(student.totalFee)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-xs font-medium text-slate-500">Discount ({student.discountPercent}%)</p>
          <p className="mt-1 text-lg font-bold text-emerald-700">- {formatTaka(student.totalDiscount)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-xs font-medium text-slate-500">Total Payable</p>
          <p className="mt-1 text-lg font-bold text-slate-900">{formatTaka(student.totalPayable)}</p>
        </div>
        <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
          <p className="text-xs font-medium text-slate-500">Total Paid</p>
          <p className="mt-1 text-lg font-bold text-emerald-700">{formatTaka(student.totalPaid)}</p>
        </div>
        <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 shadow-xs col-span-2 sm:col-span-1">
          <p className="text-xs font-medium text-amber-800">Remaining Due</p>
          <p className="mt-1 text-lg font-bold text-amber-950">{formatTaka(student.due)}</p>
        </div>
      </div>

      {/* Courses & Take Payment */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="lg:col-span-5 rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <h2 className="text-base font-semibold text-slate-900 mb-3">
            Enrolled Courses (Fee Snapshot)
          </h2>
          <div className="divide-y divide-slate-100 text-sm">
            {student.courses.map((course) => (
              <div key={course.courseId} className="py-2.5 flex justify-between">
                <span className="font-medium text-slate-800">{course.courseName}</span>
                <span className="font-semibold text-slate-900">{formatTaka(course.fee)}</span>
              </div>
            ))}
          </div>
        </div>

        <div className="lg:col-span-7 rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <div className="flex flex-wrap items-center justify-between gap-2 mb-4">
            <h2 className="text-base font-semibold text-slate-900 flex items-center gap-2">
              <Banknote className="h-5 w-5 text-indigo-600" />
              টাকা নাও (Take Payment)
            </h2>
            {selectedBranch && (
              <span className="rounded-md bg-indigo-50 px-2.5 py-1 text-xs font-medium text-indigo-800">
                Payment Branch: [{selectedBranch.branchCode}] {selectedBranch.name}
              </span>
            )}
          </div>

          <ErrorAlert error={takePaymentMutation.error} className="mb-4" />
          {paymentFormError && (
            <div role="alert" className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-900">
              {paymentFormError}
            </div>
          )}

          {lastPayment && (
            <div className="mb-4 rounded-lg border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-950 flex items-start gap-2.5">
              <CheckCircle2 className="h-5 w-5 text-emerald-600 shrink-0 mt-0.5" />
              <div>
                <p className="font-semibold">
                  Payment Collected: {formatTaka(lastPayment.amount)}
                </p>
                <p className="text-xs mt-0.5">
                  Receipt No:{' '}
                  <span className="font-mono font-bold bg-white px-1.5 py-0.5 rounded border border-emerald-200">
                    {lastPayment.receiptNumber}
                  </span>{' '}
                  · {formatDhakaDateTime(lastPayment.receivedAt)}
                </p>
              </div>
            </div>
          )}

          {student.due === 0 ? (
            <p className="rounded-lg bg-emerald-50 border border-emerald-200 p-4 text-sm text-emerald-900 font-medium">
              এই student-এর কোনো বকেয়া (due) নেই।
            </p>
          ) : (
            <form onSubmit={handleTakePayment} className="space-y-4">
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div>
                  <label htmlFor="payment-amount" className="block text-sm font-medium text-slate-700 mb-1">
                    Amount (Whole Taka, max {formatTaka(student.due)}) *
                  </label>
                  <input
                    id="payment-amount"
                    type="number"
                    required
                    min={1}
                    step={1}
                    value={amountInput}
                    onChange={(e) => {
                      setAmountInput(e.target.value);
                      paymentIdempotencyKeyRef.current = crypto.randomUUID();
                    }}
                    placeholder="e.g. 5000"
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                  />
                </div>

                <div>
                  <label htmlFor="payment-time" className="block text-sm font-medium text-slate-700 mb-1">
                    Received At (Optional, Asia/Dhaka)
                  </label>
                  <input
                    id="payment-time"
                    type="datetime-local"
                    max={toDhakaDateTimeLocalInput()}
                    value={receivedAtInput}
                    onChange={(e) => {
                      setReceivedAtInput(e.target.value);
                      paymentIdempotencyKeyRef.current = crypto.randomUUID();
                    }}
                    className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                  />
                </div>
              </div>

              <button
                type="submit"
                disabled={takePaymentMutation.isPending || !selectedBranch}
                className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
              >
                <Receipt className="h-4 w-4" />
                {takePaymentMutation.isPending ? 'Processing Payment...' : 'টাকা নাও (Collect Payment)'}
              </button>
            </form>
          )}
        </div>
      </div>

      {/* Payments & Reversals History */}
      <div className="rounded-xl border border-slate-200 bg-white shadow-xs overflow-hidden">
        <div className="border-b border-slate-200 px-5 py-4 flex items-center justify-between">
          <h2 className="text-base font-semibold text-slate-900">
            Payment &amp; Reversal History ({student.payments.length})
          </h2>
        </div>

        {reversalSuccess && (
          <div className="m-4 flex items-center gap-2 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-900">
            <CheckCircle2 className="h-4 w-4 text-emerald-600 shrink-0" />
            <span>{reversalSuccess}</span>
          </div>
        )}

        {student.payments.length === 0 ? (
          <div className="p-8 text-center text-sm text-slate-500">
            No payments recorded yet.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-600">
                <tr>
                  <th className="px-4 py-3">Receipt #</th>
                  <th className="px-4 py-3">Branch</th>
                  <th className="px-4 py-3">Received At (Dhaka)</th>
                  <th className="px-4 py-3 text-right">Amount</th>
                  <th className="px-4 py-3">Status / Reversal</th>
                  <th className="px-4 py-3 text-right">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {student.payments.map((p) => (
                  <tr key={p.id} className={p.isReversed ? 'bg-rose-50/40' : 'hover:bg-slate-50'}>
                    <td className="px-4 py-3 font-mono font-semibold text-slate-900">
                      {p.receiptNumber}
                    </td>
                    <td className="px-4 py-3 text-slate-700">
                      [{p.branchCode}] {p.branchName}
                    </td>
                    <td className="px-4 py-3 text-slate-600 whitespace-nowrap">
                      {formatDhakaDateTime(p.receivedAt)}
                    </td>
                    <td className={`px-4 py-3 text-right font-semibold ${p.isReversed ? 'line-through text-slate-400' : 'text-slate-900'}`}>
                      {formatTaka(p.amount)}
                    </td>
                    <td className="px-4 py-3">
                      {p.isReversed && p.reversal ? (
                        <div>
                          <span className="inline-flex items-center rounded-full bg-rose-100 px-2 py-0.5 text-xs font-semibold text-rose-800">
                            Reversed
                          </span>
                          <p className="text-xs text-rose-900 mt-1">
                            Reason: {p.reversal.reason}
                          </p>
                          <p className="text-xs text-slate-500">
                            {formatDhakaDateTime(p.reversal.reversedAt)}
                          </p>
                        </div>
                      ) : (
                        <span className="inline-flex items-center rounded-full bg-emerald-100 px-2 py-0.5 text-xs font-semibold text-emerald-800">
                          Active
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {!p.isReversed && (
                        <button
                          type="button"
                          onClick={() => openReverseModal(p)}
                          className="inline-flex items-center gap-1 rounded-lg border border-rose-200 bg-rose-50 px-3 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-100 cursor-pointer"
                        >
                          <RotateCcw className="h-3.5 w-3.5" />
                          Reverse
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Reversal Modal */}
      {reversingPayment && (
        <div
          role="dialog"
          aria-modal="true"
          aria-labelledby="reverse-modal-title"
          className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4"
        >
          <div className="w-full max-w-md rounded-xl bg-white p-6 shadow-xl">
            <div className="flex items-center justify-between mb-3">
              <h3 id="reverse-modal-title" className="text-lg font-bold text-slate-900">
                Reverse Payment #{reversingPayment.receiptNumber}
              </h3>
              <button
                type="button"
                onClick={() => setReversingPayment(null)}
                aria-label="Close modal"
                className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-700 cursor-pointer"
              >
                <X className="h-5 w-5" />
              </button>
            </div>

            <div className="mb-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2.5 text-sm text-rose-950">
              <p className="font-semibold">
                Full Reversal Amount: {formatTaka(reversingPayment.amount)} (Fixed — cannot be edited)
              </p>
              <p className="text-xs text-rose-800 mt-0.5">
                Original Branch: {reversingPayment.branchName}. Reversal cancels this entire receipt and its number will never be reused.
              </p>
            </div>

            <ErrorAlert error={reverseMutation.error} className="mb-3" />
            {reversalFormError && (
              <div role="alert" className="mb-3 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-900">
                {reversalFormError}
              </div>
            )}

            <form onSubmit={handleConfirmReversal} className="space-y-4">
              <div>
                <label htmlFor="reversal-reason" className="block text-sm font-medium text-slate-700 mb-1">
                  Reason for Reversal (Text only, not Taka amount) *
                </label>
                <div className="flex flex-wrap gap-1.5 mb-2">
                  {['Wrong amount entered', 'Wrong student selected', 'Duplicate entry'].map((preset) => (
                    <button
                      key={preset}
                      type="button"
                      onClick={() => {
                        setReversalReason(preset);
                        setReversalFormError(null);
                      }}
                      className="rounded-md border border-slate-200 bg-slate-50 px-2 py-1 text-xs text-slate-700 hover:bg-slate-100 cursor-pointer"
                    >
                      {preset}
                    </button>
                  ))}
                </div>
                <textarea
                  id="reversal-reason"
                  required
                  rows={3}
                  value={reversalReason}
                  onChange={(e) => {
                    setReversalReason(e.target.value);
                    setReversalFormError(null);
                  }}
                  placeholder="Write why this receipt is being reversed (e.g. Wrong amount entered)"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-rose-500 focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3">
                <button
                  type="button"
                  onClick={() => setReversingPayment(null)}
                  className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={reverseMutation.isPending}
                  className="inline-flex items-center gap-1.5 rounded-lg bg-rose-600 px-4 py-2 text-sm font-semibold text-white hover:bg-rose-700 disabled:opacity-50 cursor-pointer"
                >
                  <RotateCcw className="h-4 w-4" />
                  {reverseMutation.isPending ? 'Reversing...' : 'Confirm Reverse'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

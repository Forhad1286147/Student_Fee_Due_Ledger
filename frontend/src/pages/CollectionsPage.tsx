import { useQuery } from '@tanstack/react-query';
import { CalendarCheck2 } from 'lucide-react';
import { useState } from 'react';
import { Link } from 'react-router-dom';
import { ledgerApi } from '../api/endpoints';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import { formatDhakaDateTime, getTodayDhakaDate } from '../utils/dhakaTime';
import { formatTaka } from '../utils/formatters';

export function CollectionsPage() {
  const { branches, selectedBranchId } = useBranchContext();
  const [branchOverride, setBranchOverride] = useState('');
  const [date, setDate] = useState(() => getTodayDhakaDate());

  const effectiveBranchId = branchOverride || selectedBranchId;

  const reportQuery = useQuery({
    queryKey: ['collections', effectiveBranchId, date],
    queryFn: () => ledgerApi.getDailyCollections(effectiveBranchId, date),
    enabled: Boolean(effectiveBranchId && date),
  });

  const report = reportQuery.data;

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 flex items-center gap-2">
            <CalendarCheck2 className="h-6 w-6 text-indigo-600" />
            দৈনিক Collection Report
          </h1>
          <p className="mt-1 text-sm text-slate-600">
            Daily cash reconciliation by branch and Bangladesh date (Asia/Dhaka, UTC+6). Reversals appear on the date they were reversed at the original payment&apos;s branch.
          </p>
        </div>
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs flex flex-wrap items-end gap-4">
        <div className="min-w-60">
          <label htmlFor="collection-branch" className="block text-xs font-semibold uppercase tracking-wide text-slate-600 mb-1">
            Branch
          </label>
          <select
            id="collection-branch"
            value={effectiveBranchId}
            onChange={(e) => setBranchOverride(e.target.value)}
            className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
          >
            {branches.length === 0 ? (
              <option value="">No branches available</option>
            ) : (
              branches.map((b) => (
                <option key={b.id} value={b.id}>
                  [{b.branchCode}] {b.name}
                </option>
              ))
            )}
          </select>
        </div>

        <div>
          <label htmlFor="collection-date" className="block text-xs font-semibold uppercase tracking-wide text-slate-600 mb-1">
            Date (Asia/Dhaka)
          </label>
          <input
            id="collection-date"
            type="date"
            value={date}
            onChange={(e) => setDate(e.target.value)}
            className="rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
          />
        </div>
      </div>

      <ErrorAlert error={reportQuery.error} onRetry={() => void reportQuery.refetch()} />

      {reportQuery.isLoading ? (
        <div className="p-8 text-center text-sm text-slate-500">Loading collection report...</div>
      ) : report ? (
        <>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-3">
            <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-5 shadow-xs">
              <p className="text-xs font-semibold uppercase tracking-wide text-emerald-800">
                Total Collected ({report.payments.length})
              </p>
              <p className="mt-1 text-2xl font-bold text-emerald-950">
                {formatTaka(report.totalCollected)}
              </p>
            </div>

            <div className="rounded-xl border border-rose-200 bg-rose-50 p-5 shadow-xs">
              <p className="text-xs font-semibold uppercase tracking-wide text-rose-800">
                Total Reversed ({report.reversals.length})
              </p>
              <p className="mt-1 text-2xl font-bold text-rose-950">
                {formatTaka(report.totalReversed)}
              </p>
            </div>

            <div className="rounded-xl border border-indigo-200 bg-indigo-50 p-5 shadow-xs">
              <p className="text-xs font-semibold uppercase tracking-wide text-indigo-800">
                Net Cash Collection
              </p>
              <p className="mt-1 text-2xl font-bold text-indigo-950">
                {formatTaka(report.netCollection)}
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
            {/* Payments on this date */}
            <div className="rounded-xl border border-slate-200 bg-white shadow-xs overflow-hidden">
              <div className="border-b border-slate-200 px-5 py-3.5">
                <h2 className="text-base font-semibold text-slate-900">
                  Payments Received ({report.payments.length})
                </h2>
              </div>

              {report.payments.length === 0 ? (
                <p className="p-6 text-sm text-slate-500">No payments received on {report.date}.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="min-w-full divide-y divide-slate-200 text-sm">
                    <thead className="bg-slate-50 text-left text-xs font-semibold uppercase text-slate-600">
                      <tr>
                        <th className="px-4 py-2.5">Receipt #</th>
                        <th className="px-4 py-2.5">Student</th>
                        <th className="px-4 py-2.5">Received At</th>
                        <th className="px-4 py-2.5 text-right">Amount</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {report.payments.map((p) => (
                        <tr key={p.paymentId} className="hover:bg-slate-50">
                          <td className="px-4 py-2.5 font-mono font-semibold text-slate-900">
                            {p.receiptNumber}
                            {p.isReversed && (
                              <span className="ml-2 inline-flex rounded bg-rose-100 px-1.5 py-0.5 text-[10px] font-sans font-semibold text-rose-800">
                                Reversed
                              </span>
                            )}
                          </td>
                          <td className="px-4 py-2.5">
                            <Link
                              to={`/students/${p.studentId}`}
                              className="font-medium text-indigo-700 hover:underline"
                            >
                              {p.studentName}
                            </Link>
                            <div className="text-xs text-slate-500">{p.studentMobile}</div>
                          </td>
                          <td className="px-4 py-2.5 text-xs text-slate-600">
                            {formatDhakaDateTime(p.receivedAt)}
                          </td>
                          <td className="px-4 py-2.5 text-right font-semibold text-emerald-700">
                            {formatTaka(p.amount)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            {/* Reversals on this date */}
            <div className="rounded-xl border border-slate-200 bg-white shadow-xs overflow-hidden">
              <div className="border-b border-slate-200 px-5 py-3.5">
                <h2 className="text-base font-semibold text-slate-900">
                  Reversals Processed ({report.reversals.length})
                </h2>
              </div>

              {report.reversals.length === 0 ? (
                <p className="p-6 text-sm text-slate-500">No reversals processed on {report.date}.</p>
              ) : (
                <div className="overflow-x-auto">
                  <table className="min-w-full divide-y divide-slate-200 text-sm">
                    <thead className="bg-slate-50 text-left text-xs font-semibold uppercase text-slate-600">
                      <tr>
                        <th className="px-4 py-2.5">Receipt #</th>
                        <th className="px-4 py-2.5">Student &amp; Reason</th>
                        <th className="px-4 py-2.5">Reversed At</th>
                        <th className="px-4 py-2.5 text-right">Amount</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-slate-100">
                      {report.reversals.map((r) => (
                        <tr key={r.reversalId} className="hover:bg-slate-50">
                          <td className="px-4 py-2.5 font-mono font-semibold text-slate-900">
                            {r.receiptNumber}
                          </td>
                          <td className="px-4 py-2.5">
                            <Link
                              to={`/students/${r.studentId}`}
                              className="font-medium text-indigo-700 hover:underline"
                            >
                              {r.studentName}
                            </Link>
                            <div className="text-xs text-rose-800">{r.reason}</div>
                          </td>
                          <td className="px-4 py-2.5 text-xs text-slate-600">
                            <div>{formatDhakaDateTime(r.reversedAt)}</div>
                            <div className="text-[11px] text-slate-400">
                              Orig: {formatDhakaDateTime(r.originalReceivedAt)}
                            </div>
                          </td>
                          <td className="px-4 py-2.5 text-right font-semibold text-rose-700">
                            - {formatTaka(r.amount)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        </>
      ) : null}
    </div>
  );
}

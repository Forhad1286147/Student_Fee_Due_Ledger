import { useQuery } from '@tanstack/react-query';
import { BarChart3 } from 'lucide-react';
import { useState } from 'react';
import { ledgerApi } from '../api/endpoints';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import { formatTaka } from '../utils/formatters';

export function DueReportPage() {
  const { branches, selectedBranchId } = useBranchContext();
  const [branchOverride, setBranchOverride] = useState('');

  const effectiveBranchId = branchOverride || selectedBranchId;

  const dueQuery = useQuery({
    queryKey: ['due-report', effectiveBranchId],
    queryFn: () => ledgerApi.getBranchDueReport(effectiveBranchId),
    enabled: Boolean(effectiveBranchId),
  });

  const report = dueQuery.data;

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900 flex items-center gap-2">
          <BarChart3 className="h-6 w-6 text-indigo-600" />
          Branch Due Report (Program-wise)
        </h1>
        <p className="mt-1 text-sm text-slate-600">
          Total outstanding dues of students enrolled at a branch, grouped by program.
        </p>
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs flex flex-wrap items-end gap-4">
        <div className="min-w-64">
          <label htmlFor="due-report-branch" className="block text-xs font-semibold uppercase tracking-wide text-slate-600 mb-1">
            Enrollment Branch
          </label>
          <select
            id="due-report-branch"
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
      </div>

      <ErrorAlert error={dueQuery.error} onRetry={() => void dueQuery.refetch()} />

      {dueQuery.isLoading ? (
        <div className="p-8 text-center text-sm text-slate-500">Loading due report...</div>
      ) : report ? (
        <>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
            <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
              <p className="text-xs font-medium text-slate-500">Enrolled Students</p>
              <p className="mt-1 text-2xl font-bold text-slate-900">{report.totalStudents}</p>
            </div>
            <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs">
              <p className="text-xs font-medium text-slate-500">Total Payable</p>
              <p className="mt-1 text-2xl font-bold text-slate-900">{formatTaka(report.totalPayable)}</p>
            </div>
            <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-4 shadow-xs">
              <p className="text-xs font-medium text-emerald-800">Total Paid</p>
              <p className="mt-1 text-2xl font-bold text-emerald-950">{formatTaka(report.totalPaid)}</p>
            </div>
            <div className="rounded-xl border border-amber-200 bg-amber-50 p-4 shadow-xs">
              <p className="text-xs font-medium text-amber-800">Total Due</p>
              <p className="mt-1 text-2xl font-bold text-amber-950">{formatTaka(report.totalDue)}</p>
            </div>
          </div>

          <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xs">
            <div className="border-b border-slate-200 px-5 py-3.5">
              <h2 className="text-base font-semibold text-slate-900">
                Breakdown by Program — [{report.branchCode}] {report.branchName}
              </h2>
            </div>

            {report.programs.length === 0 ? (
              <p className="p-6 text-sm text-slate-500">No students enrolled at this branch yet.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="min-w-full divide-y divide-slate-200 text-sm">
                  <thead className="bg-slate-50 text-left text-xs font-semibold uppercase text-slate-600">
                    <tr>
                      <th className="px-4 py-3">Program</th>
                      <th className="px-4 py-3 text-right">Students</th>
                      <th className="px-4 py-3 text-right">Total Payable</th>
                      <th className="px-4 py-3 text-right">Total Paid</th>
                      <th className="px-4 py-3 text-right">Total Due</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {report.programs.map((p) => (
                      <tr key={p.programId} className="hover:bg-slate-50">
                        <td className="px-4 py-3 font-semibold text-slate-900">{p.programName}</td>
                        <td className="px-4 py-3 text-right text-slate-700">{p.studentCount}</td>
                        <td className="px-4 py-3 text-right font-medium text-slate-900">
                          {formatTaka(p.totalPayable)}
                        </td>
                        <td className="px-4 py-3 text-right font-medium text-emerald-700">
                          {formatTaka(p.totalPaid)}
                        </td>
                        <td className="px-4 py-3 text-right font-bold text-amber-900">
                          {formatTaka(p.totalDue)}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      ) : null}
    </div>
  );
}

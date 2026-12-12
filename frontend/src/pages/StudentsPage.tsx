import { useQuery } from '@tanstack/react-query';
import { ArrowRight, GraduationCap, Search, Users } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ledgerApi } from '../api/endpoints';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import { formatTaka } from '../utils/formatters';

export function StudentsPage() {
  const { selectedBranch } = useBranchContext();
  const [searchInput, setSearchInput] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [onlyCurrentBranch, setOnlyCurrentBranch] = useState(false);

  useEffect(() => {
    const timer = setTimeout(() => {
      setDebouncedSearch(searchInput.trim());
    }, 250);
    return () => clearTimeout(timer);
  }, [searchInput]);

  const branchFilter = onlyCurrentBranch && selectedBranch ? selectedBranch.id : undefined;

  const studentsQuery = useQuery({
    queryKey: ['students', debouncedSearch, branchFilter ?? 'all'],
    queryFn: () =>
      ledgerApi.getStudents({
        search: debouncedSearch || undefined,
        branchId: branchFilter,
      }),
  });

  const students = studentsQuery.data ?? [];

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-slate-900">Student তালিকা (Students &amp; Dues)</h1>
          <p className="mt-1 text-sm text-slate-600">
            Search by student name or mobile number and open any student&apos;s ledger to collect payments or reverse mistakes.
          </p>
        </div>

        <Link
          to="/enroll"
          className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700"
        >
          <GraduationCap className="h-4 w-4" />
          New Admission
        </Link>
      </div>

      <div className="rounded-xl border border-slate-200 bg-white p-4 shadow-xs flex flex-wrap items-center justify-between gap-4">
        <div className="relative flex-1 min-w-64">
          <Search className="pointer-events-none absolute left-3 top-2.5 h-4 w-4 text-slate-400" />
          <input
            type="search"
            aria-label="Search students by name or mobile"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder="নাম বা মোবাইল নম্বর দিয়ে খুঁজুন (Search by name or mobile)..."
            className="w-full rounded-lg border border-slate-300 pl-9 pr-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
          />
        </div>

        {selectedBranch && (
          <label className="inline-flex items-center gap-2 text-sm text-slate-700 cursor-pointer select-none">
            <input
              type="checkbox"
              checked={onlyCurrentBranch}
              onChange={(e) => setOnlyCurrentBranch(e.target.checked)}
              className="h-4 w-4 rounded border-slate-300 text-indigo-600"
            />
            Only enrolled in [{selectedBranch.branchCode}] {selectedBranch.name}
          </label>
        )}
      </div>

      <ErrorAlert error={studentsQuery.error} onRetry={() => void studentsQuery.refetch()} />

      <div className="overflow-hidden rounded-xl border border-slate-200 bg-white shadow-xs">
        {studentsQuery.isLoading ? (
          <div className="p-8 text-center text-sm text-slate-500">Loading students...</div>
        ) : students.length === 0 ? (
          <div className="p-10 text-center space-y-2">
            <Users className="mx-auto h-8 w-8 text-slate-400" />
            <p className="text-sm font-medium text-slate-700">No matching students found.</p>
            <p className="text-xs text-slate-500">
              Try clearing your search filter or enroll a new student.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="min-w-full divide-y divide-slate-200 text-sm">
              <thead className="bg-slate-50 text-left text-xs font-semibold uppercase tracking-wide text-slate-600">
                <tr>
                  <th className="px-4 py-3">Student</th>
                  <th className="px-4 py-3">Program &amp; Branch</th>
                  <th className="px-4 py-3 text-right">Total Payable</th>
                  <th className="px-4 py-3 text-right">Total Paid</th>
                  <th className="px-4 py-3 text-right">Due</th>
                  <th className="px-4 py-3 text-right">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {students.map((s) => (
                  <tr key={s.id} className="hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <div className="font-semibold text-slate-900">{s.name}</div>
                      <div className="text-xs text-slate-500">{s.mobile}</div>
                    </td>
                    <td className="px-4 py-3">
                      <div className="font-medium text-slate-800">{s.programName}</div>
                      <div className="text-xs text-slate-500">{s.branchName}</div>
                    </td>
                    <td className="px-4 py-3 text-right font-medium text-slate-900">
                      {formatTaka(s.totalPayable)}
                    </td>
                    <td className="px-4 py-3 text-right font-medium text-emerald-700">
                      {formatTaka(s.totalPaid)}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {s.due === 0 ? (
                        <span className="inline-flex items-center rounded-full bg-emerald-100 px-2.5 py-0.5 text-xs font-semibold text-emerald-800">
                          Paid (৳ 0)
                        </span>
                      ) : (
                        <span className="inline-flex items-center rounded-full bg-amber-100 px-2.5 py-0.5 text-xs font-semibold text-amber-900">
                          {formatTaka(s.due)}
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Link
                        to={`/students/${s.id}`}
                        className="inline-flex items-center gap-1 rounded-lg border border-indigo-200 bg-indigo-50 px-3 py-1.5 text-xs font-semibold text-indigo-700 hover:bg-indigo-100"
                      >
                        Ledger / টাকা নাও
                        <ArrowRight className="h-3.5 w-3.5" />
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

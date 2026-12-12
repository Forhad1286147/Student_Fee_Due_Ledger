import {
  BarChart3,
  Building2,
  CalendarCheck2,
  GraduationCap,
  Landmark,
  Settings,
  Users,
} from 'lucide-react';
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom';
import { useBranchContext } from '../context/useBranchContext';
import { ErrorAlert } from './ErrorAlert';

const navItems = [
  { to: '/students', label: 'Student তালিকা', icon: Users },
  { to: '/enroll', label: 'ভর্তি (Admission)', icon: GraduationCap },
  { to: '/collections', label: 'দৈনিক Collection', icon: CalendarCheck2 },
  { to: '/due-report', label: 'Due Report', icon: BarChart3 },
  { to: '/setup', label: 'Setup (Admin)', icon: Settings },
];

export function Layout() {
  const {
    branches,
    selectedBranchId,
    setSelectedBranchId,
    isLoading,
    error,
    refetchBranches,
  } = useBranchContext();

  const location = useLocation();

  return (
    <div className="min-h-screen flex flex-col bg-slate-50">
      <header className="sticky top-0 z-30 border-b border-slate-200 bg-white shadow-xs">
        <div className="mx-auto max-w-7xl px-4 sm:px-6 lg:px-8">
          <div className="flex flex-wrap items-center justify-between gap-4 py-3">
            <Link to="/students" className="flex items-center gap-2.5 text-slate-900">
              <div className="flex h-9 w-9 items-center justify-center rounded-lg bg-indigo-600 text-white">
                <Landmark className="h-5 w-5" />
              </div>
              <div>
                <span className="block text-base font-bold leading-tight">
                  Student Fee &amp; Due Ledger
                </span>
                <span className="block text-xs text-slate-500">
                  All times shown in Bangladesh Time (Asia/Dhaka, UTC+6)
                </span>
              </div>
            </Link>

            <div className="flex items-center gap-2.5">
              <Building2 className="h-4 w-4 text-indigo-600 shrink-0" />
              <label htmlFor="active-branch-select" className="text-sm font-medium text-slate-700">
                Active Branch:
              </label>
              <select
                id="active-branch-select"
                aria-label="Active Branch"
                value={selectedBranchId}
                onChange={(e) => setSelectedBranchId(e.target.value)}
                disabled={isLoading || branches.length === 0}
                className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-sm font-medium text-slate-900 shadow-xs focus:border-indigo-500 focus:outline-none disabled:bg-slate-100"
              >
                {branches.length === 0 ? (
                  <option value="">{isLoading ? 'Loading branches...' : 'No branch created yet'}</option>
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

          <nav className="flex gap-1 overflow-x-auto pb-2" aria-label="Main navigation">
            {navItems.map(({ to, label, icon: Icon }) => (
              <NavLink
                key={to}
                to={to}
                className={({ isActive }) =>
                  `inline-flex items-center gap-1.5 whitespace-nowrap rounded-lg px-3 py-1.5 text-sm font-medium transition-colors ${
                    isActive
                      ? 'bg-indigo-50 text-indigo-700'
                      : 'text-slate-600 hover:bg-slate-100 hover:text-slate-900'
                  }`
                }
              >
                <Icon className="h-4 w-4" />
                {label}
              </NavLink>
            ))}
          </nav>
        </div>
      </header>

      <main className="mx-auto w-full max-w-7xl flex-1 px-4 py-6 sm:px-6 lg:px-8">
        {Boolean(error) && (
          <ErrorAlert error={error} onRetry={refetchBranches} className="mb-5" />
        )}

        {!isLoading && !error && branches.length === 0 && location.pathname !== '/setup' && (
          <div className="mb-5 rounded-lg border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-900 flex items-center justify-between gap-3">
            <span>
              কোনো branch এখনো তৈরি করা হয়নি। শুরু করতে প্রথমে <strong>Setup (Admin)</strong> থেকে কমপক্ষে একটি branch তৈরি করুন।
            </span>
            <Link
              to="/setup"
              className="shrink-0 rounded-md bg-amber-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-amber-700"
            >
              Go to Setup
            </Link>
          </div>
        )}

        <Outlet />
      </main>
    </div>
  );
}

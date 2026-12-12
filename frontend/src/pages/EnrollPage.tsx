import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { ArrowRight, CheckCircle2, GraduationCap } from 'lucide-react';
import { useMemo, useState, type FormEvent } from 'react';
import { Link } from 'react-router-dom';
import { ledgerApi } from '../api/endpoints';
import type { ProgramDto, StudentLedgerDto } from '../api/types';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import { calculateFeePreview } from '../utils/feeCalculator';
import { formatTaka } from '../utils/formatters';

const EMPTY_PROGRAMS: ProgramDto[] = [];

export function EnrollPage() {
  const queryClient = useQueryClient();
  const { branches, selectedBranchId } = useBranchContext();

  const [name, setName] = useState('');
  const [mobile, setMobile] = useState('');
  const [branchIdOverride, setBranchIdOverride] = useState<string>('');
  const [programId, setProgramId] = useState('');
  const [selectedCourseIds, setSelectedCourseIds] = useState<string[]>([]);
  const [discountInput, setDiscountInput] = useState('0');
  const [formError, setFormError] = useState<string | null>(null);
  const [enrolledStudent, setEnrolledStudent] = useState<StudentLedgerDto | null>(null);

  const effectiveBranchId = branchIdOverride || selectedBranchId;

  const programsQuery = useQuery({
    queryKey: ['programs'],
    queryFn: ledgerApi.getPrograms,
  });

  const programs = programsQuery.data ?? EMPTY_PROGRAMS;
  const selectedProgram = useMemo(
    () => programs.find((p) => p.id === programId) ?? null,
    [programs, programId],
  );

  const selectedCourseFees = useMemo(() => {
    if (!selectedProgram) return [];
    return selectedProgram.courses
      .filter((c) => selectedCourseIds.includes(c.id))
      .map((c) => c.fee);
  }, [selectedProgram, selectedCourseIds]);

  const discountNumber = Number(discountInput || '0');
  const preview = useMemo(
    () =>
      calculateFeePreview(
        selectedCourseFees,
        Number.isFinite(discountNumber) ? discountNumber : 0,
      ),
    [selectedCourseFees, discountNumber],
  );

  const enrollMutation = useMutation({
    mutationFn: ledgerApi.enrollStudent,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['students'] });
      setEnrolledStudent(created);
      setName('');
      setMobile('');
      setSelectedCourseIds([]);
      setDiscountInput('0');
      setFormError(null);
    },
  });

  const handleProgramChange = (newProgramId: string) => {
    setProgramId(newProgramId);
    setSelectedCourseIds([]);
  };

  const toggleCourse = (courseId: string) => {
    setSelectedCourseIds((prev) =>
      prev.includes(courseId) ? prev.filter((id) => id !== courseId) : [...prev, courseId],
    );
  };

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    setFormError(null);
    setEnrolledStudent(null);

    if (!effectiveBranchId) {
      setFormError('Please select or create a branch first.');
      return;
    }
    if (!programId) {
      setFormError('Please select a program.');
      return;
    }
    if (selectedCourseIds.length === 0) {
      setFormError('Please select at least one course.');
      return;
    }

    const parsedDiscount = Number(discountInput || '0');
    if (
      !Number.isFinite(parsedDiscount) ||
      parsedDiscount < 0 ||
      parsedDiscount > 100 ||
      Math.round(parsedDiscount * 100) / 100 !== parsedDiscount
    ) {
      setFormError('Discount percent must be between 0 and 100 with at most 2 decimal places.');
      return;
    }

    enrollMutation.mutate({
      name: name.trim(),
      mobile: mobile.trim(),
      branchId: effectiveBranchId,
      programId,
      courseIds: selectedCourseIds,
      discountPercent: parsedDiscount,
    });
  };

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">ভর্তি (Student Admission)</h1>
        <p className="mt-1 text-sm text-slate-600">
          Enroll a student into a program, choose one or more courses, and apply an optional discount %.
        </p>
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="lg:col-span-7 rounded-xl border border-slate-200 bg-white p-6 shadow-xs">
          <ErrorAlert error={programsQuery.error || enrollMutation.error} className="mb-4" />
          {formError && (
            <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-900">
              {formError}
            </div>
          )}

          <form onSubmit={handleSubmit} className="space-y-4">
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label htmlFor="student-name" className="block text-sm font-medium text-slate-700 mb-1">
                  Student Name *
                </label>
                <input
                  id="student-name"
                  type="text"
                  required
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="Full name"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                />
              </div>

              <div>
                <label htmlFor="student-mobile" className="block text-sm font-medium text-slate-700 mb-1">
                  Mobile Number *
                </label>
                <input
                  id="student-mobile"
                  type="text"
                  required
                  value={mobile}
                  onChange={(e) => setMobile(e.target.value)}
                  placeholder="017XXXXXXXX"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label htmlFor="enroll-branch" className="block text-sm font-medium text-slate-700 mb-1">
                  Admission Branch *
                </label>
                <select
                  id="enroll-branch"
                  value={effectiveBranchId}
                  onChange={(e) => setBranchIdOverride(e.target.value)}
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
                <label htmlFor="enroll-program" className="block text-sm font-medium text-slate-700 mb-1">
                  Program *
                </label>
                <select
                  id="enroll-program"
                  required
                  value={programId}
                  onChange={(e) => handleProgramChange(e.target.value)}
                  className="w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                >
                  <option value="">Select a program...</option>
                  {programs.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div>
              <div className="flex items-center justify-between mb-2">
                <span className="text-sm font-medium text-slate-700">Select Courses *</span>
                {selectedProgram && selectedProgram.courses.length > 0 && (
                  <button
                    type="button"
                    onClick={() =>
                      setSelectedCourseIds(selectedProgram.courses.map((c) => c.id))
                    }
                    className="text-xs font-medium text-indigo-600 hover:underline cursor-pointer"
                  >
                    Select all
                  </button>
                )}
              </div>

              {!selectedProgram ? (
                <p className="rounded-lg border border-dashed border-slate-300 p-4 text-sm text-slate-500">
                  Choose a program above to see its available courses.
                </p>
              ) : (
                <div className="grid grid-cols-1 gap-2 sm:grid-cols-2">
                  {selectedProgram.courses.map((course) => {
                    const checked = selectedCourseIds.includes(course.id);
                    return (
                      <label
                        key={course.id}
                        className={`flex items-center justify-between rounded-lg border px-3 py-2.5 text-sm cursor-pointer transition-colors ${
                          checked
                            ? 'border-indigo-500 bg-indigo-50 text-indigo-950'
                            : 'border-slate-200 hover:bg-slate-50'
                        }`}
                      >
                        <span className="flex items-center gap-2 font-medium">
                          <input
                            type="checkbox"
                            checked={checked}
                            onChange={() => toggleCourse(course.id)}
                            className="h-4 w-4 rounded border-slate-300 text-indigo-600"
                          />
                          {course.name}
                        </span>
                        <span className="font-semibold text-slate-700">
                          {formatTaka(course.fee)}
                        </span>
                      </label>
                    );
                  })}
                </div>
              )}
            </div>

            <div className="max-w-xs">
              <label htmlFor="discount-percent" className="block text-sm font-medium text-slate-700 mb-1">
                Discount % (0 – 100, max 2 decimals)
              </label>
              <input
                id="discount-percent"
                type="number"
                min={0}
                max={100}
                step="0.01"
                value={discountInput}
                onChange={(e) => setDiscountInput(e.target.value)}
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
            </div>

            <button
              type="submit"
              disabled={enrollMutation.isPending || branches.length === 0}
              className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-5 py-2.5 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
            >
              <GraduationCap className="h-4 w-4" />
              {enrollMutation.isPending ? 'Enrolling...' : 'Save Admission'}
            </button>
          </form>
        </div>

        <div className="lg:col-span-5 space-y-6">
          {/* Live Fee Preview */}
          <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
            <h2 className="text-base font-semibold text-slate-900 mb-3">Live Fee Preview</h2>
            <dl className="space-y-2 text-sm">
              <div className="flex justify-between text-slate-600">
                <dt>Selected Courses ({selectedCourseFees.length})</dt>
                <dd className="font-medium text-slate-900">{formatTaka(preview.totalFee)}</dd>
              </div>
              <div className="flex justify-between text-slate-600">
                <dt>Discount ({Number.isFinite(discountNumber) ? discountNumber : 0}%)</dt>
                <dd className="font-medium text-emerald-700">
                  - {formatTaka(preview.totalDiscount)}
                </dd>
              </div>
              <div className="border-t border-slate-200 pt-2 flex justify-between text-base font-bold text-slate-900">
                <dt>Total Payable</dt>
                <dd>{formatTaka(preview.totalPayable)}</dd>
              </div>
            </dl>
          </div>

          {/* Saved Admission Summary */}
          {enrolledStudent && (
            <div className="rounded-xl border border-emerald-200 bg-emerald-50 p-5 shadow-xs space-y-4">
              <div className="flex items-center gap-2 text-emerald-900">
                <CheckCircle2 className="h-5 w-5 text-emerald-600 shrink-0" />
                <h2 className="text-base font-bold">Admission Saved Successfully</h2>
              </div>

              <div className="text-sm text-emerald-950 space-y-1">
                <p>
                  <strong>Student:</strong> {enrolledStudent.name} ({enrolledStudent.mobile})
                </p>
                <p>
                  <strong>Program:</strong> {enrolledStudent.programName}
                </p>
                <p>
                  <strong>Branch:</strong> {enrolledStudent.branchName}
                </p>
              </div>

              <div className="rounded-lg bg-white p-3 border border-emerald-200 space-y-2 text-sm">
                <p className="font-semibold text-slate-800">Course-wise Fee Breakdown</p>
                {enrolledStudent.courses.map((c) => (
                  <div key={c.courseId} className="flex justify-between text-slate-700">
                    <span>{c.courseName}</span>
                    <span>{formatTaka(c.fee)}</span>
                  </div>
                ))}
                <div className="border-t border-slate-100 pt-2 flex justify-between text-slate-600">
                  <span>Total Fee</span>
                  <span>{formatTaka(enrolledStudent.totalFee)}</span>
                </div>
                <div className="flex justify-between text-emerald-700">
                  <span>Discount ({enrolledStudent.discountPercent}%)</span>
                  <span>- {formatTaka(enrolledStudent.totalDiscount)}</span>
                </div>
                <div className="border-t border-slate-200 pt-2 flex justify-between font-bold text-slate-900">
                  <span>Payable / Due</span>
                  <span>{formatTaka(enrolledStudent.totalPayable)}</span>
                </div>
              </div>

              <Link
                to={`/students/${enrolledStudent.id}`}
                className="inline-flex items-center gap-2 rounded-lg bg-emerald-700 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-800"
              >
                Open Student Ledger &amp; Take Payment
                <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

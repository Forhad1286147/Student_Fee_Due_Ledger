import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Building2, CheckCircle2, Edit3, Plus, Trash2 } from 'lucide-react';
import { useState, type FormEvent } from 'react';
import { ledgerApi } from '../api/endpoints';
import type { CourseDto } from '../api/types';
import { ErrorAlert } from '../components/ErrorAlert';
import { useBranchContext } from '../context/useBranchContext';
import { formatDhakaDateTime } from '../utils/dhakaTime';
import { formatTaka } from '../utils/formatters';

interface DraftCourse {
  key: string;
  name: string;
  fee: string;
}

export function SetupPage() {
  const queryClient = useQueryClient();
  const { branches, selectedBranchId, setSelectedBranchId } = useBranchContext();

  // Branch creation state
  const [branchName, setBranchName] = useState('');
  const [branchCode, setBranchCode] = useState('');
  const [branchAddress, setBranchAddress] = useState('');
  const [branchSuccess, setBranchSuccess] = useState<string | null>(null);

  // Program creation state
  const [programName, setProgramName] = useState('');
  const [programDesc, setProgramDesc] = useState('');
  const [draftCourses, setDraftCourses] = useState<DraftCourse[]>([
    { key: crypto.randomUUID(), name: '', fee: '' },
  ]);
  const [programSuccess, setProgramSuccess] = useState<string | null>(null);
  const [programFormError, setProgramFormError] = useState<string | null>(null);

  // Course fee edit state
  const [editingCourseId, setEditingCourseId] = useState<string | null>(null);
  const [editingFee, setEditingFee] = useState('');
  const [feeSuccess, setFeeSuccess] = useState<string | null>(null);

  const programsQuery = useQuery({
    queryKey: ['programs'],
    queryFn: ledgerApi.getPrograms,
  });

  const createBranchMutation = useMutation({
    mutationFn: ledgerApi.createBranch,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['branches'] });
      if (!selectedBranchId) {
        setSelectedBranchId(created.id);
      }
      setBranchName('');
      setBranchCode('');
      setBranchAddress('');
      setBranchSuccess(`Branch "[${created.branchCode}] ${created.name}" created.`);
    },
  });

  const createProgramMutation = useMutation({
    mutationFn: ledgerApi.createProgram,
    onSuccess: (created) => {
      void queryClient.invalidateQueries({ queryKey: ['programs'] });
      setProgramName('');
      setProgramDesc('');
      setDraftCourses([{ key: crypto.randomUUID(), name: '', fee: '' }]);
      setProgramFormError(null);
      setProgramSuccess(`Program "${created.name}" created with ${created.courses.length} course(s).`);
    },
  });

  const updateFeeMutation = useMutation({
    mutationFn: ({ courseId, fee }: { courseId: string; fee: number }) =>
      ledgerApi.updateCourseFee(courseId, { fee }),
    onSuccess: (updated) => {
      void queryClient.invalidateQueries({ queryKey: ['programs'] });
      setEditingCourseId(null);
      setEditingFee('');
      setFeeSuccess(
        `Updated "${updated.name}" fee to ${formatTaka(updated.fee)}. Already-enrolled students are unaffected.`,
      );
    },
  });

  const handleCreateBranch = (e: FormEvent) => {
    e.preventDefault();
    setBranchSuccess(null);
    createBranchMutation.mutate({
      name: branchName.trim(),
      branchCode: branchCode.trim() ? branchCode.trim() : null,
      address: branchAddress.trim() ? branchAddress.trim() : null,
    });
  };

  const handleAddCourseRow = () => {
    setDraftCourses((prev) => [...prev, { key: crypto.randomUUID(), name: '', fee: '' }]);
  };

  const handleRemoveCourseRow = (key: string) => {
    setDraftCourses((prev) => (prev.length > 1 ? prev.filter((c) => c.key !== key) : prev));
  };

  const handleCreateProgram = (e: FormEvent) => {
    e.preventDefault();
    setProgramSuccess(null);
    setProgramFormError(null);

    const parsedCourses = draftCourses.map((c) => ({
      name: c.name.trim(),
      fee: Number(c.fee),
    }));

    if (!programName.trim()) {
      setProgramFormError('Program name is required.');
      return;
    }

    if (
      parsedCourses.some(
        (c) => !c.name || !Number.isInteger(c.fee) || c.fee <= 0,
      )
    ) {
      setProgramFormError('Every course must have a name and a positive whole-Taka fee.');
      return;
    }

    createProgramMutation.mutate({
      name: programName.trim(),
      description: programDesc.trim() ? programDesc.trim() : null,
      courses: parsedCourses,
    });
  };

  const startEditingCourse = (course: CourseDto) => {
    setFeeSuccess(null);
    setEditingCourseId(course.id);
    setEditingFee(String(course.fee));
  };

  const handleSaveCourseFee = (courseId: string) => {
    const parsed = Number(editingFee);
    if (!Number.isInteger(parsed) || parsed <= 0) {
      return;
    }
    updateFeeMutation.mutate({ courseId, fee: parsed });
  };

  return (
    <div className="space-y-8">
      <div>
        <h1 className="text-2xl font-bold text-slate-900">Setup (Admin)</h1>
        <p className="mt-1 text-sm text-slate-600">
          Manage branches, create training programs with courses, and update course fees.
        </p>
      </div>

      {/* Branches Section */}
      <section className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <h2 className="text-lg font-semibold text-slate-900 mb-4 flex items-center gap-2">
            <Building2 className="h-5 w-5 text-indigo-600" />
            Create Branch
          </h2>

          <ErrorAlert error={createBranchMutation.error} className="mb-4" />
          {branchSuccess && (
            <div className="mb-4 flex items-center gap-2 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-900">
              <CheckCircle2 className="h-4 w-4 text-emerald-600 shrink-0" />
              <span>{branchSuccess}</span>
            </div>
          )}

          <form onSubmit={handleCreateBranch} className="space-y-4">
            <div>
              <label htmlFor="branch-name" className="block text-sm font-medium text-slate-700 mb-1">
                Branch Name *
              </label>
              <input
                id="branch-name"
                type="text"
                required
                value={branchName}
                onChange={(e) => setBranchName(e.target.value)}
                placeholder="e.g. Dhaka Dhanmondi Branch"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
            </div>

            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label htmlFor="branch-code" className="block text-sm font-medium text-slate-700 mb-1">
                  Branch Code (Optional, 3 digits)
                </label>
                <input
                  id="branch-code"
                  type="text"
                  maxLength={3}
                  value={branchCode}
                  onChange={(e) => setBranchCode(e.target.value.replace(/\D/g, ''))}
                  placeholder="Auto (e.g. 001)"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                />
              </div>

              <div>
                <label htmlFor="branch-address" className="block text-sm font-medium text-slate-700 mb-1">
                  Address (Optional)
                </label>
                <input
                  id="branch-address"
                  type="text"
                  value={branchAddress}
                  onChange={(e) => setBranchAddress(e.target.value)}
                  placeholder="City / Area"
                  className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                />
              </div>
            </div>

            <button
              type="submit"
              disabled={createBranchMutation.isPending}
              className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
            >
              <Plus className="h-4 w-4" />
              {createBranchMutation.isPending ? 'Creating...' : 'Create Branch'}
            </button>
          </form>
        </div>

        <div className="rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <h2 className="text-lg font-semibold text-slate-900 mb-4">
            Branches ({branches.length})
          </h2>

          {branches.length === 0 ? (
            <p className="text-sm text-slate-500">No branches created yet.</p>
          ) : (
            <div className="divide-y divide-slate-100 max-h-72 overflow-y-auto">
              {branches.map((b) => (
                <div key={b.id} className="py-2.5 flex items-center justify-between gap-3">
                  <div>
                    <div className="flex items-center gap-2">
                      <span className="inline-flex items-center rounded bg-slate-100 px-2 py-0.5 text-xs font-mono font-semibold text-slate-800">
                        {b.branchCode}
                      </span>
                      <span className="text-sm font-semibold text-slate-900">{b.name}</span>
                    </div>
                    {b.address && <p className="text-xs text-slate-500 mt-0.5">{b.address}</p>}
                  </div>
                  <span className="text-xs text-slate-400 whitespace-nowrap">
                    {formatDhakaDateTime(b.createdAt)}
                  </span>
                </div>
              ))}
            </div>
          )}
        </div>
      </section>

      {/* Programs & Courses Section */}
      <section className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        <div className="lg:col-span-5 rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <h2 className="text-lg font-semibold text-slate-900 mb-4">
            Create Program with Courses
          </h2>

          <ErrorAlert error={createProgramMutation.error} className="mb-4" />
          {programFormError && (
            <div className="mb-4 rounded-lg border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-900">
              {programFormError}
            </div>
          )}
          {programSuccess && (
            <div className="mb-4 flex items-center gap-2 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-900">
              <CheckCircle2 className="h-4 w-4 text-emerald-600 shrink-0" />
              <span>{programSuccess}</span>
            </div>
          )}

          <form onSubmit={handleCreateProgram} className="space-y-4">
            <div>
              <label htmlFor="program-name" className="block text-sm font-medium text-slate-700 mb-1">
                Program Name *
              </label>
              <input
                id="program-name"
                type="text"
                required
                value={programName}
                onChange={(e) => setProgramName(e.target.value)}
                placeholder="e.g. Web Development - Spring 2027 Batch"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
            </div>

            <div>
              <label htmlFor="program-desc" className="block text-sm font-medium text-slate-700 mb-1">
                Description (Optional)
              </label>
              <input
                id="program-desc"
                type="text"
                value={programDesc}
                onChange={(e) => setProgramDesc(e.target.value)}
                placeholder="Short summary"
                className="w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
            </div>

            <div>
              <div className="flex items-center justify-between mb-2">
                <span className="text-sm font-medium text-slate-700">Courses (Whole Taka) *</span>
                <button
                  type="button"
                  onClick={handleAddCourseRow}
                  className="inline-flex items-center gap-1 rounded-md border border-indigo-200 bg-indigo-50 px-2.5 py-1 text-xs font-medium text-indigo-700 hover:bg-indigo-100 cursor-pointer"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Add Course
                </button>
              </div>

              <div className="space-y-2">
                {draftCourses.map((course, index) => (
                  <div key={course.key} className="flex items-center gap-2">
                    <input
                      type="text"
                      required
                      aria-label={`Course ${index + 1} name`}
                      value={course.name}
                      onChange={(e) =>
                        setDraftCourses((prev) =>
                          prev.map((c) =>
                            c.key === course.key ? { ...c, name: e.target.value } : c,
                          ),
                        )
                      }
                      placeholder="Course name (e.g. Backend)"
                      className="flex-1 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                    />
                    <input
                      type="number"
                      required
                      min={1}
                      step={1}
                      aria-label={`Course ${index + 1} fee`}
                      value={course.fee}
                      onChange={(e) =>
                        setDraftCourses((prev) =>
                          prev.map((c) =>
                            c.key === course.key ? { ...c, fee: e.target.value } : c,
                          ),
                        )
                      }
                      placeholder="Fee (৳)"
                      className="w-28 rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
                    />
                    {draftCourses.length > 1 && (
                      <button
                        type="button"
                        onClick={() => handleRemoveCourseRow(course.key)}
                        aria-label="Remove course"
                        className="rounded-lg p-2 text-slate-400 hover:bg-red-50 hover:text-red-600 cursor-pointer"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    )}
                  </div>
                ))}
              </div>
            </div>

            <button
              type="submit"
              disabled={createProgramMutation.isPending}
              className="inline-flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
            >
              <Plus className="h-4 w-4" />
              {createProgramMutation.isPending ? 'Saving...' : 'Create Program'}
            </button>
          </form>
        </div>

        <div className="lg:col-span-7 rounded-xl border border-slate-200 bg-white p-5 shadow-xs">
          <h2 className="text-lg font-semibold text-slate-900 mb-4">
            Programs &amp; Course Fees
          </h2>

          <ErrorAlert error={programsQuery.error || updateFeeMutation.error} className="mb-4" />
          {feeSuccess && (
            <div className="mb-4 flex items-center gap-2 rounded-lg border border-emerald-200 bg-emerald-50 px-3 py-2 text-sm text-emerald-900">
              <CheckCircle2 className="h-4 w-4 text-emerald-600 shrink-0" />
              <span>{feeSuccess}</span>
            </div>
          )}

          {programsQuery.isLoading ? (
            <p className="text-sm text-slate-500">Loading programs...</p>
          ) : (programsQuery.data?.length ?? 0) === 0 ? (
            <p className="text-sm text-slate-500">No programs created yet.</p>
          ) : (
            <div className="space-y-4">
              {programsQuery.data!.map((program) => (
                <div key={program.id} className="rounded-lg border border-slate-200 p-4">
                  <div className="flex items-start justify-between gap-2 mb-3">
                    <div>
                      <h3 className="font-semibold text-slate-900">{program.name}</h3>
                      {program.description && (
                        <p className="text-xs text-slate-500">{program.description}</p>
                      )}
                    </div>
                    <span className="text-xs font-medium text-slate-500">
                      {program.courses.length} course(s)
                    </span>
                  </div>

                  <div className="divide-y divide-slate-100">
                    {program.courses.map((course) => {
                      const isEditing = editingCourseId === course.id;
                      return (
                        <div
                          key={course.id}
                          className="py-2 flex flex-wrap items-center justify-between gap-3"
                        >
                          <span className="text-sm font-medium text-slate-800">{course.name}</span>

                          {isEditing ? (
                            <div className="flex items-center gap-2">
                              <input
                                type="number"
                                min={1}
                                step={1}
                                value={editingFee}
                                onChange={(e) => setEditingFee(e.target.value)}
                                className="w-28 rounded-md border border-indigo-400 px-2.5 py-1 text-sm focus:outline-none"
                              />
                              <button
                                type="button"
                                disabled={updateFeeMutation.isPending}
                                onClick={() => handleSaveCourseFee(course.id)}
                                className="rounded-md bg-indigo-600 px-2.5 py-1 text-xs font-semibold text-white hover:bg-indigo-700 disabled:opacity-50 cursor-pointer"
                              >
                                Save
                              </button>
                              <button
                                type="button"
                                onClick={() => setEditingCourseId(null)}
                                className="rounded-md border border-slate-300 px-2.5 py-1 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
                              >
                                Cancel
                              </button>
                            </div>
                          ) : (
                            <div className="flex items-center gap-3">
                              <span className="text-sm font-semibold text-slate-900">
                                {formatTaka(course.fee)}
                              </span>
                              <button
                                type="button"
                                onClick={() => startEditingCourse(course)}
                                className="inline-flex items-center gap-1 rounded-md border border-slate-200 px-2 py-1 text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                              >
                                <Edit3 className="h-3.5 w-3.5" />
                                Change Fee
                              </button>
                            </div>
                          )}
                        </div>
                      );
                    })}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </section>
    </div>
  );
}

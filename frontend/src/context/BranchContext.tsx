import { useQuery } from '@tanstack/react-query';
import { useCallback, useMemo, useState, type ReactNode } from 'react';
import { ledgerApi } from '../api/endpoints';
import type { BranchDto } from '../api/types';
import { BranchContext, type BranchContextValue } from './branchContextDef';

const STORAGE_KEY = 'student_fee_ledger.active_branch_id';
const EMPTY_BRANCHES: BranchDto[] = [];

export function BranchProvider({ children }: { children: ReactNode }) {
  const [storedBranchId, setStoredBranchId] = useState<string>(() => {
    try {
      return localStorage.getItem(STORAGE_KEY) ?? '';
    } catch {
      return '';
    }
  });

  const branchesQuery = useQuery({
    queryKey: ['branches'],
    queryFn: ledgerApi.getBranches,
  });

  const branches = branchesQuery.data ?? EMPTY_BRANCHES;
  const { isLoading, error, refetch } = branchesQuery;

  const setSelectedBranchId = useCallback((id: string) => {
    setStoredBranchId(id);
    try {
      if (id) {
        localStorage.setItem(STORAGE_KEY, id);
      } else {
        localStorage.removeItem(STORAGE_KEY);
      }
    } catch {
      // Ignore storage access restrictions
    }
  }, []);

  const selectedBranch = useMemo(() => {
    if (branches.length === 0) return null;
    return branches.find((b) => b.id === storedBranchId) ?? branches[0];
  }, [branches, storedBranchId]);

  const selectedBranchId = selectedBranch?.id ?? '';

  const refetchBranches = useCallback(() => {
    void refetch();
  }, [refetch]);

  const value = useMemo<BranchContextValue>(
    () => ({
      branches,
      selectedBranchId,
      selectedBranch,
      setSelectedBranchId,
      isLoading,
      error,
      refetchBranches,
    }),
    [branches, selectedBranchId, selectedBranch, setSelectedBranchId, isLoading, error, refetchBranches],
  );

  return <BranchContext.Provider value={value}>{children}</BranchContext.Provider>;
}

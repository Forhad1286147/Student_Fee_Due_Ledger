import { useQuery } from '@tanstack/react-query';
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { ledgerApi } from '../api/endpoints';
import type { BranchDto } from '../api/types';

const STORAGE_KEY = 'student_fee_ledger.active_branch_id';

interface BranchContextValue {
  branches: BranchDto[];
  selectedBranchId: string;
  selectedBranch: BranchDto | null;
  setSelectedBranchId: (id: string) => void;
  isLoading: boolean;
  error: unknown;
  refetchBranches: () => void;
}

const BranchContext = createContext<BranchContextValue | null>(null);

export function BranchProvider({ children }: { children: ReactNode }) {
  const [selectedBranchId, setSelectedBranchIdState] = useState<string>(() => {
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

  const branches = branchesQuery.data ?? [];

  const setSelectedBranchId = useCallback((id: string) => {
    setSelectedBranchIdState(id);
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

  useEffect(() => {
    if (branches.length === 0) return;
    const stillExists = branches.some((b) => b.id === selectedBranchId);
    if (!selectedBranchId || !stillExists) {
      setSelectedBranchId(branches[0].id);
    }
  }, [branches, selectedBranchId, setSelectedBranchId]);

  const selectedBranch = useMemo(
    () => branches.find((b) => b.id === selectedBranchId) ?? null,
    [branches, selectedBranchId],
  );

  const value = useMemo<BranchContextValue>(
    () => ({
      branches,
      selectedBranchId,
      selectedBranch,
      setSelectedBranchId,
      isLoading: branchesQuery.isLoading,
      error: branchesQuery.error,
      refetchBranches: () => {
        void branchesQuery.refetch();
      },
    }),
    [
      branches,
      selectedBranchId,
      selectedBranch,
      setSelectedBranchId,
      branchesQuery.isLoading,
      branchesQuery.error,
      branchesQuery.refetch,
    ],
  );

  return <BranchContext.Provider value={value}>{children}</BranchContext.Provider>;
}

export function useBranchContext(): BranchContextValue {
  const ctx = useContext(BranchContext);
  if (!ctx) {
    throw new Error('useBranchContext must be used inside BranchProvider.');
  }
  return ctx;
}

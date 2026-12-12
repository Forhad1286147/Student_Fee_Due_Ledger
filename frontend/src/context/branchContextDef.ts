import { createContext } from 'react';
import type { BranchDto } from '../api/types';

export interface BranchContextValue {
  branches: BranchDto[];
  selectedBranchId: string;
  selectedBranch: BranchDto | null;
  setSelectedBranchId: (id: string) => void;
  isLoading: boolean;
  error: unknown;
  refetchBranches: () => void;
}

export const BranchContext = createContext<BranchContextValue | null>(null);

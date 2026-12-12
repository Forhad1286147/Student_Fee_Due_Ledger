import { useContext } from 'react';
import { BranchContext, type BranchContextValue } from './branchContextDef';

export function useBranchContext(): BranchContextValue {
  const ctx = useContext(BranchContext);
  if (!ctx) {
    throw new Error('useBranchContext must be used inside BranchProvider.');
  }
  return ctx;
}

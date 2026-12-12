export interface FeePreview {
  totalFee: number;
  totalDiscount: number;
  totalPayable: number;
}

/**
 * Mirrors backend FeeCalculator using integer basis-point arithmetic so .5 always rounds up
 * without IEEE-754 floating-point drift (e.g. 87.5 -> 88, 86.5 -> 87).
 */
export function calculateFeePreview(
  courseFees: number[],
  discountPercent: number,
): FeePreview {
  const totalFee = courseFees.reduce((sum, fee) => sum + Math.max(0, Math.trunc(fee)), 0);
  const clampedPercent = Math.min(100, Math.max(0, discountPercent));
  const basisPoints = Math.round(clampedPercent * 100);
  const totalDiscount = Math.floor((totalFee * basisPoints + 5000) / 10000);
  const totalPayable = totalFee - totalDiscount;

  return {
    totalFee,
    totalDiscount,
    totalPayable,
  };
}

import { describe, expect, it } from 'vitest';
import { calculateFeePreview } from '../utils/feeCalculator';

describe('calculateFeePreview', () => {
  it('rounds .5 discount half-up to whole Taka (matching backend AwayFromZero)', () => {
    expect(calculateFeePreview([1750], 5)).toEqual({
      totalFee: 1750,
      totalDiscount: 88,
      totalPayable: 1662,
    });

    expect(calculateFeePreview([1730], 5)).toEqual({
      totalFee: 1730,
      totalDiscount: 87,
      totalPayable: 1643,
    });

    expect(calculateFeePreview([1000], 14.55)).toEqual({
      totalFee: 1000,
      totalDiscount: 146,
      totalPayable: 854,
    });
  });
});

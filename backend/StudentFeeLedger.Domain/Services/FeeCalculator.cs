using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Domain.Services;

/// <summary>
/// Pure domain calculations for fees, discounts (midpoint .5 rounds up), payables, and dues.
/// All monetary amounts are in whole Taka.
/// </summary>
public static class FeeCalculator
{
    public static long CalculateDiscount(long totalFee, decimal discountPercent)
    {
        if (totalFee < 0)
        {
            throw new BusinessRuleException("Total fee cannot be negative.");
        }

        if (discountPercent < 0m || discountPercent > 100m)
        {
            throw new BusinessRuleException("Discount percent must be between 0 and 100.");
        }

        if (decimal.Round(discountPercent, 2) != discountPercent)
        {
            throw new BusinessRuleException("Discount percent can have at most 2 decimal places.");
        }

        var rawDiscount = totalFee * discountPercent / 100m;
        return (long)Math.Round(rawDiscount, 0, MidpointRounding.AwayFromZero);
    }

    public static long CalculatePayable(long totalFee, long totalDiscount)
    {
        if (totalDiscount < 0 || totalDiscount > totalFee)
        {
            throw new BusinessRuleException("Total discount cannot exceed total fee.");
        }

        return totalFee - totalDiscount;
    }

    public static long CalculateDue(long totalPayable, long totalNonReversedPayments)
    {
        if (totalNonReversedPayments < 0)
        {
            throw new BusinessRuleException("Total payments cannot be negative.");
        }

        return totalPayable - totalNonReversedPayments;
    }
}

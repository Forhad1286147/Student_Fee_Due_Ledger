using StudentFeeLedger.Domain.Exceptions;

namespace StudentFeeLedger.Domain.Services;

/// <summary>
/// Formats 10-digit branch-identifiable sequential receipt numbers:
/// [3-digit branch code 001-999][7-digit sequence 0000001-9999999], e.g. 0010000001.
/// </summary>
public static class ReceiptNumberFormatter
{
    public const int TotalLength = 10;
    public const int BranchCodeLength = 3;
    public const int SequenceLength = 7;
    public const int MaxBranchCodeNumber = 999;
    public const long MaxSequenceNumber = 9_999_999;

    public static string FormatBranchCode(int branchCodeNumber)
    {
        if (branchCodeNumber is < 1 or > MaxBranchCodeNumber)
        {
            throw new BusinessRuleException($"Branch code number must be between 1 and {MaxBranchCodeNumber}.");
        }

        return branchCodeNumber.ToString("D3");
    }

    public static bool IsValidBranchCode(string branchCode)
    {
        return !string.IsNullOrWhiteSpace(branchCode)
               && branchCode.Length == BranchCodeLength
               && branchCode.All(char.IsAsciiDigit)
               && int.TryParse(branchCode, out var num)
               && num is >= 1 and <= MaxBranchCodeNumber;
    }

    public static string Format(string branchCode, long sequenceNumber)
    {
        if (!IsValidBranchCode(branchCode))
        {
            throw new BusinessRuleException("Branch code must be a 3-digit number between 001 and 999.");
        }

        if (sequenceNumber is < 1 or > MaxSequenceNumber)
        {
            throw new BusinessRuleException($"Receipt sequence number must be between 1 and {MaxSequenceNumber}.");
        }

        return $"{branchCode}{sequenceNumber:D7}";
    }

    public static string ExtractBranchCode(string receiptNumber)
    {
        if (string.IsNullOrWhiteSpace(receiptNumber)
            || receiptNumber.Length != TotalLength
            || !receiptNumber.All(char.IsAsciiDigit))
        {
            throw new BusinessRuleException("Receipt number must be exactly 10 digits.");
        }

        return receiptNumber[..BranchCodeLength];
    }
}

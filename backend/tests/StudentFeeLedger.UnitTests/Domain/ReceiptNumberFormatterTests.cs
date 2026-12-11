using Shouldly;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.UnitTests.Domain;

public class ReceiptNumberFormatterTests
{
    [Theory]
    [InlineData("001", 1, "0010000001")]
    [InlineData("012", 45, "0120000045")]
    [InlineData("999", 9999999, "9999999999")]
    public void Format_ValidInputs_ShouldReturn10DigitReceiptWithBranchPrefix(
        string branchCode,
        long sequence,
        string expected)
    {
        var receipt = ReceiptNumberFormatter.Format(branchCode, sequence);

        receipt.ShouldBe(expected);
        receipt.Length.ShouldBe(10);
        ReceiptNumberFormatter.ExtractBranchCode(receipt).ShouldBe(branchCode);
    }

    [Theory]
    [InlineData("000", 1)]
    [InlineData("1000", 1)]
    [InlineData("abc", 1)]
    [InlineData("001", 0)]
    [InlineData("001", 10_000_000)]
    public void Format_InvalidInputs_ShouldThrowBusinessRuleException(string branchCode, long sequence)
    {
        Should.Throw<BusinessRuleException>(() => ReceiptNumberFormatter.Format(branchCode, sequence));
    }
}

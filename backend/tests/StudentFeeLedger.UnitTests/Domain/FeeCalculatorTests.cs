using Shouldly;
using StudentFeeLedger.Domain.Exceptions;
using StudentFeeLedger.Domain.Services;

namespace StudentFeeLedger.UnitTests.Domain;

public class FeeCalculatorTests
{
    [Theory]
    [InlineData(583, 15.0, 87)]     // 583 * 15% = 87.45 -> 87
    [InlineData(1750, 5.0, 88)]     // 1750 * 5% = 87.5 -> 88 (PDF example: .5 rounds up)
    [InlineData(1730, 5.0, 87)]     // 1730 * 5% = 86.5 -> 87 (verifies AwayFromZero, not ToEven)
    [InlineData(10000, 15.0, 1500)]
    [InlineData(10000, 0.0, 0)]
    [InlineData(10000, 100.0, 10000)]
    [InlineData(1000, 12.35, 124)]  // 123.5 -> 124
    public void CalculateDiscount_ShouldRoundHalfUpToWholeTaka(
        long totalFee,
        decimal discountPercent,
        long expectedDiscount)
    {
        var result = FeeCalculator.CalculateDiscount(totalFee, discountPercent);

        result.ShouldBe(expectedDiscount);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(100.01)]
    [InlineData(12.345)]
    public void CalculateDiscount_InvalidPercent_ShouldThrowBusinessRuleException(decimal discountPercent)
    {
        Should.Throw<BusinessRuleException>(() => FeeCalculator.CalculateDiscount(1000, discountPercent));
    }

    [Fact]
    public void CalculatePayableAndDue_ShouldComputeCorrectAmounts()
    {
        var discount = FeeCalculator.CalculateDiscount(15000, 15m);
        var payable = FeeCalculator.CalculatePayable(15000, discount);
        var due = FeeCalculator.CalculateDue(payable, 5000);

        discount.ShouldBe(2250);
        payable.ShouldBe(12750);
        due.ShouldBe(7750);
    }
}

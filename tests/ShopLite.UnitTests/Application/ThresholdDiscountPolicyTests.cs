using Microsoft.Extensions.Options;
using ShopLite.Application.Discounts;

namespace ShopLite.UnitTests.Application;

public class ThresholdDiscountPolicyTests
{
    // Options.Create wraps a value in IOptions<T>, so no host or appsettings.json is needed.
    private static ThresholdDiscountPolicy PolicyWith(bool enabled, decimal threshold = 100m, decimal percent = 10m) =>
        new(Options.Create(new DiscountOptions { Enabled = enabled, Threshold = threshold, Percent = percent }));

    // Business rule 4: the flag must be on.
    [Fact]
    public void Calculate_WhenDisabled_ReturnsZero()
    {
        Assert.Equal(0m, PolicyWith(enabled: false).Calculate(1_000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(99.99)]
    public void Calculate_WhenBelowThreshold_ReturnsZero(double subtotal)
    {
        Assert.Equal(0m, PolicyWith(enabled: true).Calculate((decimal)subtotal));
    }

    // The threshold is inclusive: exactly 100 gets the discount.
    [Theory]
    [InlineData(100, 10.00)]
    [InlineData(150, 15.00)]
    [InlineData(1000, 100.00)]
    public void Calculate_WhenAtOrAboveThreshold_ReturnsPercentOfSubtotal(double subtotal, double expected)
    {
        Assert.Equal((decimal)expected, PolicyWith(enabled: true).Calculate((decimal)subtotal));
    }

    [Fact]
    public void Calculate_UsesConfiguredPercentAndThreshold()
    {
        // 25% of 200 = 50.00, and 200 is above the custom threshold of 150
        var policy = PolicyWith(enabled: true, threshold: 150m, percent: 25m);

        Assert.Equal(50.00m, policy.Calculate(200m));
        Assert.Equal(0m, policy.Calculate(149.99m));
    }

    // Rounding rule: 2 decimals, halves round away from zero (the way people round money).
    // 10% of 100.05 is 10.005, which must become 10.01 (banker's rounding would give 10.00).
    [Fact]
    public void Calculate_RoundsToTwoDecimals_HalvesAwayFromZero()
    {
        Assert.Equal(10.01m, PolicyWith(enabled: true).Calculate(100.05m));
    }
}

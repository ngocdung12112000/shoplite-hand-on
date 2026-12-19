using Microsoft.Extensions.Options;
using ShopLite.Domain.Orders;

namespace ShopLite.Application.Discounts;

// Business rule 4: orders with a subtotal at or above the threshold get a percentage off,
// but only while the discount is enabled.
public sealed class ThresholdDiscountPolicy(IOptions<DiscountOptions> options) : IDiscountPolicy
{
    private DiscountOptions Settings => options.Value;

    public decimal Calculate(decimal subtotal)
    {
        if (!Settings.Enabled) return 0m;
        if (subtotal < Settings.Threshold) return 0m;

        // Money: 2 decimals, halves round away from zero (10.005 becomes 10.01).
        return Math.Round(subtotal * Settings.Percent / 100m, 2, MidpointRounding.AwayFromZero);
    }
}

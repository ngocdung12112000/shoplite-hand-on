using System.ComponentModel.DataAnnotations;

namespace ShopLite.Application.Discounts;

// Bound from the "Discount" section of configuration (appsettings.json, environment variables, ...).
// Day 3 uses it in ThresholdDiscountPolicy; Day 7 replaces Enabled with a real feature flag.
public sealed class DiscountOptions
{
    public const string SectionName = "Discount";

    public bool Enabled { get; init; }

    // Subtotal at which the discount starts (inclusive).
    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Discount:Threshold must be greater than 0.")]
    public decimal Threshold { get; init; } = 100m;

    // Percentage taken off, e.g. 10 means 10%.
    [Range(0, 100, ErrorMessage = "Discount:Percent must be between 0 and 100.")]
    public decimal Percent { get; init; } = 10m;
}

namespace ShopLite.Domain.Orders;

// Lives in the Domain so Order can ask for a discount without knowing how it is decided
// (configuration, feature flag, ...). The implementation lives in the Application layer.
public interface IDiscountPolicy
{
    // Returns the amount to take off the subtotal (not a percentage).
    decimal Calculate(decimal subtotal);
}

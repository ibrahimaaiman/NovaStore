using NovaStore.DataAccess.ViewModels;

namespace NovaStore.DataAccess.Models;

public class Order
{
    public string Id { get; set; } = "";
    public string? CustomerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public CheckoutInput Customer { get; set; } = new();
    public List<OrderItem> Items { get; set; } = new();
    public decimal Subtotal { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total => Subtotal + Shipping;
    public string Status { get; set; } = "New";

    public DateTime? ExpectedShipDate { get; set; }
    public DateTime? ExpectedDeliveryDate { get; set; }
}

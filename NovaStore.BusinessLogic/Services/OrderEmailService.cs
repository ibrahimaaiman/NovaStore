using System.Globalization;
using System.Text;
using NovaStore.DataAccess.Models;

namespace NovaStore.BusinessLogic.Services;

public sealed class OrderEmailService : IOrderEmailService
{
    private readonly IEmailSender _emailSender;

    public OrderEmailService(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    public Task SendConfirmationAsync(Order order, string email)
    {
        var message = new StringBuilder()
            .AppendLine($"Hello {order.Customer.FullName},")
            .AppendLine()
            .AppendLine("Your NOVA order has been confirmed.")
            .AppendLine($"Order number: {order.Id}")
            .AppendLine($"Order date: {order.CreatedAt.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture)} UTC")
            .AppendLine()
            .AppendLine("Items:");

        foreach (var item in order.Items)
        {
            var lineTotal = item.Price * item.Quantity;
            message.AppendLine(
                $"- {item.Name} x {item.Quantity}: {lineTotal.ToString("N2", CultureInfo.InvariantCulture)} EGP");
        }

        message.AppendLine()
            .AppendLine($"Subtotal: {order.Subtotal.ToString("N2", CultureInfo.InvariantCulture)} EGP")
            .AppendLine($"Shipping: {order.Shipping.ToString("N2", CultureInfo.InvariantCulture)} EGP")
            .AppendLine($"Total: {order.Total.ToString("N2", CultureInfo.InvariantCulture)} EGP")
            .AppendLine()
            .AppendLine($"Payment method: {GetPaymentMethodName(order.Customer.PaymentMethod)}");

        if (order.Customer.PaymentMethod is "Card" or "Wallet")
        {
            message.AppendLine(
                "No online payment was processed. This email confirms the order only.");
        }

        message.AppendLine()
            .AppendLine("Delivery details:")
            .AppendLine(order.Customer.FullName)
            .AppendLine(order.Customer.Phone)
            .AppendLine(order.Customer.Address)
            .AppendLine(order.Customer.Governorate)
            .AppendLine()
            .AppendLine("Thank you for shopping with NOVA.");

        return _emailSender.SendAsync(email, $"NOVA order confirmation - {order.Id}", message.ToString());
    }

    public Task SendDeliveryConfirmationAsync(Order order, string email)
    {
        var message = new StringBuilder()
            .AppendLine($"Hello {order.Customer.FullName},")
            .AppendLine()
            .AppendLine("Your NOVA order has been marked as delivered.")
            .AppendLine($"Order number: {order.Id}")
            .AppendLine($"Order total: {order.Total.ToString("N2", CultureInfo.InvariantCulture)} EGP")
            .AppendLine($"Delivery address: {order.Customer.Address}, {order.Customer.Governorate}")
            .AppendLine()
            .AppendLine("We hope you have received your order. If you have not, please contact our support team.")
            .AppendLine()
            .AppendLine("Thank you for shopping with NOVA.")
            .ToString();

        return _emailSender.SendAsync(email, $"Your NOVA order {order.Id} has been delivered", message);
    }

    private static string GetPaymentMethodName(string paymentMethod) => paymentMethod switch
    {
        "Cash" => "Cash on delivery",
        "Card" => "Credit / debit card selected",
        "Wallet" => "Mobile wallet selected",
        _ => paymentMethod
    };
}

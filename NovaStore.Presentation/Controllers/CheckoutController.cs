using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using NovaStore.BusinessLogic.Services;
using NovaStore.DataAccess.Models;
using NovaStore.DataAccess.ViewModels;

namespace NovaStore.Presentation.Controllers;

[Authorize(Roles = "User,Admin")]
public class CheckoutController : Controller
{
    private readonly IStoreService _store;
    private readonly PaymentService _paymentService;
    private readonly IUserService _users;
    private readonly IOrderEmailService _orderEmailService;
    private readonly ILogger<CheckoutController> _logger;

    private const decimal FreeShippingThreshold = 1500m;

    private static readonly Dictionary<string, decimal> ShippingRates =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Cairo"] = 50m,
            ["Giza"] = 50m,
            ["Qalyubia"] = 50m,

            ["Alexandria"] = 70m,
            ["Beheira"] = 70m,
            ["Kafr El Sheikh"] = 70m,
            ["Gharbia"] = 70m,
            ["Monufia"] = 70m,
            ["Dakahlia"] = 70m,
            ["Damietta"] = 70m,
            ["Sharqia"] = 70m,
            ["Port Said"] = 70m,
            ["Ismailia"] = 70m,
            ["Suez"] = 70m,
            ["North Sinai"] = 70m,
            ["South Sinai"] = 70m,
            ["Matrouh"] = 70m,
            ["Red Sea"] = 70m,

            ["Fayoum"] = 80m,
            ["Beni Suef"] = 80m,
            ["Minya"] = 80m,
            ["Assiut"] = 80m,
            ["Sohag"] = 80m,
            ["Qena"] = 80m,
            ["Luxor"] = 80m,
            ["Aswan"] = 80m,
            ["New Valley"] = 80m
        };

    private static readonly HashSet<string> UpperEgyptGovernorates =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Fayoum",
            "Beni Suef",
            "Minya",
            "Assiut",
            "Sohag",
            "Qena",
            "Luxor",
            "Aswan",
            "New Valley"
        };

    private static readonly HashSet<string> CairoRegionGovernorates =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Cairo",
            "Giza",
            "Qalyubia"
        };

    public CheckoutController(
        IStoreService store,
        PaymentService paymentService,
        IUserService users,
        IOrderEmailService orderEmailService,
        ILogger<CheckoutController> logger)
    {
        _store = store;
        _paymentService = paymentService;
        _users = users;
        _orderEmailService = orderEmailService;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var lines = CurrentLines();

        if (lines.Count == 0)
            return RedirectToAction("Index", "Cart");

        ViewBag.Lines = lines;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId)
            ? null
            : await _users.FindById(userId);

        if (user is null)
            return Challenge();

        return View(new CheckoutInput
        {
            FullName = user.FullName,
            Phone = user.PhoneNumber ?? "",
            Address = user.Address ?? ""
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutInput input)
    {
        var lines = CurrentLines();

        if (lines.Count == 0)
            return RedirectToAction("Index", "Cart");

        ViewBag.Lines = lines;

        input.Governorate = (input.Governorate ?? "").Trim();

        if (!ShippingRates.ContainsKey(input.Governorate))
        {
            ModelState.AddModelError(
                nameof(input.Governorate),
                "Please select a valid governorate."
            );
        }

        if (!_paymentService.IsValidPaymentMethod(input.PaymentMethod))
        {
            ModelState.AddModelError(
                nameof(input.PaymentMethod),
                "Please select a valid payment method."
            );
        }

        if (!ModelState.IsValid)
            return View(input);

        if (lines.Any(x => x.Quantity <= 0 || x.Quantity > x.Product.Stock))
        {
            ModelState.AddModelError(
                "",
                "Some items are out of stock. Please update your cart."
            );

            return View(input);
        }

        var sub = lines.Sum(x => x.Total);

        var shipping = sub >= FreeShippingThreshold
            ? 0m
            : ShippingRates[input.Governorate];

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId)
            ? null
            : await _users.FindById(userId);

        if (user is null)
            return Challenge();

        var orderDate = DateTime.UtcNow;
        var expectedShipDate = orderDate.Date.AddDays(2);
        var expectedDeliveryDate = GetExpectedDeliveryDate(
            input.Governorate,
            orderDate.Date
        );

        var order = new Order
        {
            Id = "NV-" +
                 orderDate.ToString("yyyyMMdd") +
                 "-" +
                 Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),

            CreatedAt = orderDate,
            ExpectedShipDate = expectedShipDate,
            ExpectedDeliveryDate = expectedDeliveryDate,

            Customer = new CheckoutInput
            {
                FullName = input.FullName.Trim(),
                Email = user.Email ?? "",
                Phone = input.Phone.Trim(),
                Governorate = input.Governorate,
                Address = input.Address.Trim(),
                PaymentMethod = input.PaymentMethod,
                WalletProvider = input.PaymentMethod == "Wallet"
                    ? input.WalletProvider
                    : null
            },

            CustomerId = user.Id,
            Subtotal = sub,
            Shipping = shipping,

            Items = lines.Select(x => new OrderItem
            {
                Name = x.Product.Name,
                Price = x.Product.Price,
                Quantity = x.Quantity,
                Image = x.Product.Image
            }).ToList()
        };

        _store.AddOrder(order);

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            try
            {
                await _orderEmailService.SendConfirmationAsync(order, user.Email);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception,
                    "Could not send confirmation email for order {OrderId} to customer {CustomerId}",
                    order.Id,
                    user.Id);

                TempData["Toast"] =
                    "Your order was placed, but we could not send the confirmation email.";
            }
        }
        else
        {
            _logger.LogWarning(
                "Could not send confirmation email for order {OrderId}: the customer has no email address",
                order.Id);
        }

        var allOrders = _store.Orders();

        foreach (var line in lines)
        {
            var item = _store.Find(line.Product.Id);

            if (item != null)
            {
                item.Stock -= line.Quantity;

                var totalSold = allOrders
                    .Where(o => !string.Equals(
                        o.Status,
                        "Cancelled",
                        StringComparison.OrdinalIgnoreCase))
                    .SelectMany(o => o.Items)
                    .Where(i => string.Equals(
                        i.Name,
                        item.Name,
                        StringComparison.OrdinalIgnoreCase))
                    .Sum(i => i.Quantity);

                if (totalSold > 20)
                    item.Badge = "BEST SELLER";

                _store.Upsert(item);
            }
        }

        HttpContext.Session.SetCart(new Cart());

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(customerId))
            _store.SaveCart(customerId, new Cart());

        return RedirectToAction("Success", new { id = order.Id });
    }

    private static DateTime GetExpectedDeliveryDate(
        string governorate,
        DateTime orderDate)
    {
        if (CairoRegionGovernorates.Contains(governorate))
            return orderDate.AddDays(3);

        if (UpperEgyptGovernorates.Contains(governorate))
            return orderDate.AddDays(4);

        return orderDate.AddDays(5);
    }

    private List<CartDisplay> CurrentLines()
    {
        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(customerId))
        {
            var savedCart = _store.CartForUser(customerId);

            if (savedCart is not null)
            {
                HttpContext.Session.SetCart(savedCart);
            }
            else
            {
                _store.SaveCart(customerId, HttpContext.Session.GetCart());
            }
        }

        return HttpContext.Session.Details(_store);
    }

    public IActionResult Success(string id)
    {
        var order = _store.Orders()
            .FirstOrDefault(x => x.Id == id);

        if (order == null)
            return NotFound();

        return View(order);
    }
}

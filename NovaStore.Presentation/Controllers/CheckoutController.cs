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

    public CheckoutController(IStoreService store, PaymentService paymentService, IUserService users)
    {
        _store = store;
        _paymentService = paymentService;
        _users = users;
    }

    public async Task<IActionResult> Index()
    {
        var lines = CurrentLines();

        if (lines.Count == 0)
            return RedirectToAction("Index", "Cart");

        ViewBag.Lines = lines;

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _users.FindById(userId);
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

        if (!_paymentService.IsValidPaymentMethod(input.PaymentMethod))
        {
            ModelState.AddModelError(
                nameof(input.PaymentMethod),
                "Please select a valid payment method."
            );
        }

        if (!ModelState.IsValid)
        {
            ViewBag.Lines = lines;
            return View(input);
        }

        if (lines.Any(x => x.Quantity <= 0 || x.Quantity > x.Product.Stock))
        {
            ModelState.AddModelError(
                "",
                "Some items are out of stock. Please update your cart."
            );

            ViewBag.Lines = lines;
            return View(input);
        }

        var sub = lines.Sum(x => x.Total);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _users.FindById(userId);
        if (user is null)
            return Challenge();

        var shipping = sub >= 1500 ? 0m : 80m;

        var order = new Order
        {
            Id = "NV-" +
                 DateTime.UtcNow.ToString("yyyyMMdd") +
                 "-" +
                 Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
            Customer = new CheckoutInput
            {
                FullName = input.FullName.Trim(),
                Email = user.Email ?? "",
                Phone = input.Phone.Trim(),
                Address = input.Address.Trim(),
                PaymentMethod = input.PaymentMethod,
                WalletProvider = input.PaymentMethod == "Wallet" ? input.WalletProvider : null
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

        var allOrders = _store.Orders();

        foreach (var line in lines)
        {
            var item = _store.Find(line.Product.Id);

            if (item != null)
            {
                item.Stock -= line.Quantity;

                var totalSold = allOrders
                    .Where(o => !string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                    .SelectMany(o => o.Items)
                    .Where(i => string.Equals(i.Name, item.Name, StringComparison.OrdinalIgnoreCase))
                    .Sum(i => i.Quantity);

                if (totalSold > 20)
                {
                    item.Badge = "BEST SELLER";
                }

                _store.Upsert(item);
            }
        }

        HttpContext.Session.SetCart(new Cart());

        var customerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrEmpty(customerId))
            _store.SaveCart(customerId, new Cart());

        return RedirectToAction("Success", new { id = order.Id });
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

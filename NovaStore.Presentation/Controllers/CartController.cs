using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using NovaStore.DataAccess.Models;
using NovaStore.BusinessLogic.Services;

namespace NovaStore.Presentation.Controllers;

public class CartController : Controller
{
    private readonly IStoreService _store;

    public CartController(IStoreService store)
    {
        _store = store;
    }

    public IActionResult Index()
    {
        HttpContext.Session.SetCart(CurrentCart());
        return View(HttpContext.Session.Details(_store));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Add(int id, int quantity = 1, string? returnUrl = null)
    {
        var product = _store.Find(id);
        if (product is null)
            return NotFound();

        if (product.Stock <= 0)
        {
            TempData["Toast"] = "This item is currently out of stock.";
            return RedirectToAction(nameof(Index));
        }

        var cart = CurrentCart();
        var line = cart.Items.FirstOrDefault(x => x.ProductId == id);

        if (line is null)
            cart.Items.Add(new() { ProductId = id, Quantity = Math.Clamp(quantity, 1, product.Stock) });
        else
            line.Quantity = Math.Clamp(line.Quantity + quantity, 1, product.Stock);

        SaveCart(cart);
        TempData["Toast"] = "Added to your bag!";

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Update(int id, int quantity)
    {
        var cart = CurrentCart();
        var line = cart.Items.FirstOrDefault(x => x.ProductId == id);
        var product = _store.Find(id);

        if (line is null || product is null)
            return UpdateError("This item is no longer in your cart.", StatusCodes.Status404NotFound);

        if (quantity < 1 || quantity > product.Stock)
            return UpdateError($"Choose a quantity from 1 to {product.Stock} for this item.", StatusCodes.Status400BadRequest, line.Quantity);

        line.Quantity = quantity;
        SaveCart(cart);

        var lines = HttpContext.Session.Details(_store);
        var subtotal = lines.Sum(x => x.Total);

        if (WantsJson())
        {
            return Json(new
            {
                id,
                quantity,
                lineTotal = line.Quantity * product.Price,
                subtotal,
                cartQuantity = lines.Sum(x => x.Quantity)
            });
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Remove(int id)
    {
        var cart = CurrentCart();
        cart.Items.RemoveAll(x => x.ProductId == id);
        SaveCart(cart);
        return RedirectToAction(nameof(Index));
    }

    private Cart CurrentCart()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(userId))
        {
            var savedCart = _store.CartForUser(userId);

            if (savedCart is not null)
                return savedCart;

            return HttpContext.Session.GetCart();
        }

        return HttpContext.Session.GetCart();
    }

    private void SaveCart(Cart cart)
    {
        HttpContext.Session.SetCart(cart);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!string.IsNullOrEmpty(userId))
            _store.SaveCart(userId, cart);
    }

    private bool WantsJson() =>
        Request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    private IActionResult UpdateError(string message, int statusCode, int? quantity = null)
    {
        if (WantsJson())
            return StatusCode(statusCode, new { message, quantity });

        TempData["Toast"] = message;
        return RedirectToAction(nameof(Index));
    }
}

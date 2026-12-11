using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NovaStore.DataAccess.Models;
using NovaStore.DataAccess.Reviews;
using NovaStore.DataAccess.ViewModels;
using NovaStore.BusinessLogic.Services;

namespace NovaStore.Presentation.Controllers;

public class ShopController : Controller
{
    private const decimal PriceFilterLimit = 2000m;

    private readonly IStoreService _store;
    private readonly IUserService _users;

    public ShopController(IStoreService store, IUserService users)
    {
        _store = store;
        _users = users;
    }

    public async Task<IActionResult> Index(string? category, string? q, string sort = "featured")
    {
        var all = _store.Products().AsEnumerable();

        if (!string.IsNullOrWhiteSpace(category))
            all = all.Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(q))
            all = all.Where(x =>
                x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                x.Description.Contains(q, StringComparison.OrdinalIgnoreCase));

        if (sort == "under")
            all = all.Where(x => x.Price < PriceFilterLimit);
        else if (sort == "over")
            all = all.Where(x => x.Price > PriceFilterLimit);

        all = sort switch
        {
            "price-low" => all.OrderBy(x => x.Price),
            "price-high" => all.OrderByDescending(x => x.Price),
            "name" => all.OrderBy(x => x.Name),
            _ => all.OrderByDescending(x => x.Featured).ThenBy(x => x.Id)
        };

        ViewBag.Category = category;
        ViewBag.Query = q;
        ViewBag.Sort = sort;
        ViewBag.Categories = _store.Categories().Select(x => x.Name).Order().ToList();

        var customer = await CurrentCustomer();
        ViewBag.FavoriteProductIds = customer?.FavoriteProductIds ?? new List<int>();

        return View(all.ToList());
    }

    public async Task<IActionResult> Details(int id)
    {
        var p = _store.Find(id);

        if (p == null)
            return NotFound();

        ViewBag.Related = _store.Products()
            .Where(x => x.Category == p.Category && x.Id != id)
            .Take(4)
            .ToList();

        var customer = await CurrentCustomer();
        ViewBag.FavoriteProductIds = customer?.FavoriteProductIds ?? new List<int>();

        return View(BuildDetailsModel(p, customer));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int id, ReviewInput input)
    {
        var customer = await CurrentCustomer();
        if (customer is null)
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Details), new { id }) });
        var product = _store.Find(id);
        if (product is null) return NotFound();

        if (!ModelState.IsValid)
            return View("Details", BuildDetailsModel(product, customer, input));
        if (!_store.AddReview(id, customer.Id, customer.FullName, input))
        {
            TempData["ReviewError"] = "You have already reviewed this product, or the review could not be saved.";
        }
        else TempData["Toast"] = "Your review has been saved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Helpful(int reviewId, int productId)
    {
        var customer = await CurrentCustomer();
        if (customer is null)
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Details), new { id = productId }) });
        if (_store.AddHelpfulVote(reviewId, customer.Id)) TempData["Toast"] = "Thanks for your feedback.";
        else TempData["ReviewError"] = "You have already voted, or this vote is not available.";
        return RedirectToAction(nameof(Details), new { id = productId });
    }

    private async Task<ApplicationUser?> CurrentCustomer()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrEmpty(userId) ? null : await _users.FindById(userId);
    }

    private ProductDetailsViewModel BuildDetailsModel(Product product, ApplicationUser? customer,
        ReviewInput? input = null)
    {
        var reviews = _store.Reviews(product.Id);
        ViewBag.Related = _store.Products()
            .Where(x => x.Category == product.Category && x.Id != product.Id)
            .Take(4)
            .ToList();
        ViewBag.FavoriteProductIds = customer?.FavoriteProductIds ?? new List<int>();
        return new ProductDetailsViewModel
        {
            Product = product,
            Reviews = reviews,
            Rating = _store.GetRatingSummary(product.Id),
            ReviewInput = input ?? new ReviewInput(),
            IsAuthenticated = customer is not null,
            CurrentCustomerId = customer?.Id,
            HasReviewed = customer is not null && reviews.Any(x => x.CustomerId == customer.Id)
        };
    }

    [HttpGet]
    public async Task<IActionResult> Favorites()
    {
        var customer = await CurrentCustomer();
        if (customer is null)
        {
            return RedirectToAction("Login", "Account", new
            {
                returnUrl = "/Shop/Favorites"
            });
        }

        var products = _store.Products()
            .Where(p => customer.FavoriteProductIds.Contains(p.Id))
            .ToList();

        ViewBag.FavoriteProductIds = customer.FavoriteProductIds;

        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddFavorite(int id, string? returnUrl = null)
    {
        var customer = await CurrentCustomer();
        if (customer is null)
        {
            var destination = returnUrl ?? Url.Action(nameof(Details), new { id });
            var loginUrl = Url.Action("Login", "Account", new { returnUrl = destination });

            if (WantsJson())
                return Json(new { requiresLogin = true, loginUrl });

            return RedirectToAction("Login", "Account", new
            {
                returnUrl = destination
            });
        }

        var added = await _users.AddFavorite(customer.Id, id);

        if (WantsJson())
        {
            return Json(new
            {
                success = added,
                isFavorite = added,
                nextAction = added
                    ? Url.Action(nameof(RemoveFavorite), "Shop")
                    : Url.Action(nameof(AddFavorite), "Shop")
            });
        }

        if (added)
            TempData["Toast"] = "Added to your favorites.";
        else
            TempData["Toast"] = "Could not add this product to favorites.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFavorite(int id, string? returnUrl = null)
    {
        var customer = await CurrentCustomer();
        if (customer is null)
        {
            var loginUrl = Url.Action("Login", "Account");

            if (WantsJson())
                return Json(new { requiresLogin = true, loginUrl });

            return RedirectToAction("Login", "Account");
        }

        var removed = await _users.RemoveFavorite(customer.Id, id);

        if (WantsJson())
        {
            return Json(new
            {
                success = removed,
                isFavorite = !removed,
                nextAction = removed
                    ? Url.Action(nameof(AddFavorite), "Shop")
                    : Url.Action(nameof(RemoveFavorite), "Shop")
            });
        }

        if (removed)
            TempData["Toast"] = "Removed from your favorites.";
        else
            TempData["Toast"] = "Could not remove this product.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Favorites));
    }

    private bool WantsJson() =>
        Request.Headers["Accept"].ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}

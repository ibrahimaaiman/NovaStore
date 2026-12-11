using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.BusinessLogic.Services;
using NovaStore.DataAccess.Models;

namespace NovaStore.Presentation.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private static readonly string[] AllowedImageExtensions = [".jpg", ".jpeg", ".png", ".webp", ".gif"];
    private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB

    private readonly IStoreService _store;
    private readonly IUserService _users;
    private readonly IOrderEmailService _orderEmailService;
    private readonly ILogger<AdminController> _logger;
    private readonly IWebHostEnvironment _env;

    public AdminController(
        IStoreService store,
        IUserService users,
        IOrderEmailService orderEmailService,
        ILogger<AdminController> logger,
        IWebHostEnvironment env)
    {
        _store = store;
        _users = users;
        _orderEmailService = orderEmailService;
        _logger = logger;
        _env = env;
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null) =>
        RedirectToAction("Login", "Account", new { accountType = "Admin", returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _users.SignOut();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Index()
    {
        ViewBag.Orders = _store.Orders()
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        ViewBag.Categories = _store.Categories();

        return View(_store.Products());
    }

    public IActionResult Details(int id)
    {
        var product = _store.Find(id);
        return product is null ? NotFound() : View(product);
    }

    public IActionResult Edit(int id = 0)
    {
        ViewBag.Categories = _store.Categories();
        return View(id == 0 ? new Product() : _store.Find(id) ?? new Product());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Product product, IFormFile? imageFile)
    {
        bool isNewProduct = product.Id == 0;
        var existing = isNewProduct ? null : _store.Find(product.Id);

        if (imageFile is not null && imageFile.Length > 0)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            if (!AllowedImageExtensions.Contains(ext))
            {
                ModelState.AddModelError("imageFile", "invalidImageFormat");
            }
            else if (imageFile.Length > MaxImageBytes)
            {
                ModelState.AddModelError("imageFile", "imageTooLarge");
            }
        }

        if (!ModelState.IsValid ||
            !_store.Categories().Any(category =>
                category.Name.Equals(product.Category, StringComparison.OrdinalIgnoreCase)))
        {
            if (ModelState.IsValid)
                ModelState.AddModelError(nameof(product.Category), "chooseExistingCategory");

            if (!isNewProduct && existing is not null)
                product.Image = existing.Image;

            ViewBag.Categories = _store.Categories();
            return View(product);
        }

        if (imageFile is not null && imageFile.Length > 0)
        {
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            var uploadsFolder = Path.Combine(_env.WebRootPath, "images", "products");

            Directory.CreateDirectory(uploadsFolder);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await imageFile.CopyToAsync(stream);

            product.Image = $"/images/products/{fileName}";
        }
        else if (!isNewProduct && existing is not null)
        {
            product.Image = existing.Image;
        }
        else if (string.IsNullOrWhiteSpace(product.Image))
        {
            product.Image = "/images/placeholder.svg";
        }

        if (isNewProduct)
        {
            product.Badge = "NEW";
        }
        else
        {
            product.Badge = existing?.Badge ?? "";
            product.Rating = existing?.Rating ?? product.Rating;
        }

        _store.Upsert(product);

        TempData["Toast"] = isNewProduct
            ? "productAddedNewBadge"
            : "productUpdated";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Delete(int id)
    {
        _store.Delete(id);
        TempData["Toast"] = "productDeleted";

        return RedirectToAction(nameof(Index));
    }

    public IActionResult Categories()
    {
        ViewBag.Products = _store.Products();
        return View(_store.Categories());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult AddCategory(Category category, string? returnUrl = null)
    {
        if (!ModelState.IsValid || !_store.AddCategory(category))
        {
            TempData["CategoryError"] = "invalidCategoryName";
        }
        else
        {
            TempData["Toast"] = "categoryAdded";
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult EditCategory(Category category)
    {
        if (!ModelState.IsValid || !_store.UpdateCategory(category))
        {
            TempData["CategoryError"] = "categoryUpdateFailed";
        }
        else
        {
            TempData["Toast"] = "categoryUpdated";
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult DeleteCategory(int id)
    {
        if (!_store.DeleteCategory(id))
        {
            TempData["CategoryError"] = "categoryDeleteFailed";
        }
        else
        {
            TempData["Toast"] = "categoryDeleted";
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Status(string id, string status, string? returnUrl = null)
    {
        var order = _store.Orders()
            .FirstOrDefault(o => o.Id == id);

        if (order is null)
            return NotFound();

        var currentStatus = order.Status?.Trim();
        var requestedStatus = status?.Trim();

        var isValidTransition =
            (string.Equals(currentStatus, "New", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(requestedStatus, "Processing", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(requestedStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)))
            ||
            (string.Equals(currentStatus, "Processing", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(requestedStatus, "Shipped", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(requestedStatus, "Cancelled", StringComparison.OrdinalIgnoreCase)));

        if (!isValidTransition)
        {
            TempData["Toast"] = "invalidOrderStatusChange";
        }
        else
        {
            SetOrderStatus(id, requestedStatus!);
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
  public async Task<IActionResult> MarkDelivered(string id, string? returnUrl = null)
    {
        var order = _store.Orders()
            .FirstOrDefault(existingOrder => existingOrder.Id == id);

        if (order is null)
            return NotFound();

        if (!string.Equals(order.Status, "Shipped", StringComparison.OrdinalIgnoreCase))
        {
            TempData["Toast"] = "onlyShippedCanBeDelivered";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
    return LocalRedirect(returnUrl);

return RedirectToAction(nameof(Index));
        }

        SetOrderStatus(id, "Delivered");

        var customerEmail = order.Customer?.Email;

        if (string.IsNullOrWhiteSpace(customerEmail))
        {
            _logger.LogWarning(
                "Order {OrderId} was delivered but has no customer email address",
                id);

            TempData["Toast"] = "deliveredNoCustomerEmail";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
    return LocalRedirect(returnUrl);

return RedirectToAction(nameof(Index));
        }

        try
        {
            await _orderEmailService.SendDeliveryConfirmationAsync(order, customerEmail);

            TempData["Toast"] = "deliveredEmailSent";
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Could not send delivery confirmation for order {OrderId}",
                id);

            TempData["Toast"] = "deliveredEmailFailed";
        }

     if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
    return LocalRedirect(returnUrl);

return RedirectToAction(nameof(Index));
    }

    private void SetOrderStatus(string id, string status)
    {
        _store.UpdateStatus(id, status);

        var allOrders = _store.Orders();
        var targetOrder = allOrders.FirstOrDefault(order => order.Id == id);

        if (targetOrder is null)
            return;

        var allProducts = _store.Products();

        foreach (var orderItem in targetOrder.Items)
        {
            var product = allProducts.FirstOrDefault(existingProduct =>
                existingProduct.Name.Equals(
                    orderItem.Name,
                    StringComparison.OrdinalIgnoreCase));

            if (product is null)
                continue;

            var totalSold = allOrders
                .Where(order => !string.Equals(
                    order.Status,
                    "Cancelled",
                    StringComparison.OrdinalIgnoreCase))
                .SelectMany(order => order.Items)
                .Where(item => string.Equals(
                    item.Name,
                    product.Name,
                    StringComparison.OrdinalIgnoreCase))
                .Sum(item => item.Quantity);

            if (totalSold > 20)
            {
                product.Badge = "BEST SELLER";
                _store.Upsert(product);
            }
            else if (string.Equals(
                product.Badge?.Trim(),
                "BEST SELLER",
                StringComparison.OrdinalIgnoreCase))
            {
                product.Badge = "";
                _store.Upsert(product);
            }
        }

        TempData["Toast"] = "orderStatusUpdated";
    }

    
}

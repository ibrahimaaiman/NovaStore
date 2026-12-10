using System.Security.Claims;
using System.Net.Mail;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NovaStore.BusinessLogic.Services;
using NovaStore.DataAccess.Models;
using NovaStore.DataAccess.ViewModels;

namespace NovaStore.Presentation.Controllers;

public class AccountController : Controller
{
    private const string PendingLoginUser = "PendingLoginUserId";
    private const string PendingLoginRemember = "PendingLoginRememberMe";
    private const string PendingLoginReturnUrl = "PendingLoginReturnUrl";
    private const string PasswordResetUser = "PasswordResetUserId";
    private const string PasswordResetToken = "PasswordResetToken";

    private readonly IUserService _users;
    private readonly IStoreService _store;

    public AccountController(IUserService users, IStoreService store)
    {
        _users = users;
        _store = store;
    }

    private string? CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<IActionResult> Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return await AuthenticatedDestination();

        ViewBag.ReturnUrl = returnUrl;
        return View(new RegisterInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return View(input);

        (ApplicationUser? User, Microsoft.AspNetCore.Identity.IdentityResult Result) registration;

        try
        {
            registration = await _users.Register(input);
        }
        catch (InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty,
                "Email delivery is not configured. Please try again later.");
            return View(input);
        }
        catch (SmtpException)
        {
            ModelState.AddModelError(string.Empty,
                "We could not send your verification code. Please try again.");
            return View(input);
        }

        var (user, result) = registration;

        if (!result.Succeeded || user is null)
        {
            AddIdentityErrors(result.Errors, nameof(input.UserName));
            return View(input);
        }

        HttpContext.Session.SetString(PendingLoginUser, user.Id);
        HttpContext.Session.SetString(PendingLoginReturnUrl, returnUrl ?? "");

        return RedirectToAction(nameof(VerifyRegistrationCode));
    }

    [HttpGet]
    public IActionResult VerifyRegistrationCode()
    {
        if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString(PendingLoginUser)))
            return RedirectToAction(nameof(Register));

        return View(new LoginOtpInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyRegistrationCode(LoginOtpInput input)
    {
        var userId = HttpContext.Session.GetString(PendingLoginUser);

        if (string.IsNullOrWhiteSpace(userId))
            return RedirectToAction(nameof(Register));

        if (!ModelState.IsValid)
            return View(input);

        if (!await _users.VerifyRegistrationOtp(userId, input.Code))
        {
            ModelState.AddModelError(nameof(input.Code),
                "The code is incorrect or has expired.");
            return View(input);
        }

        var returnUrl = HttpContext.Session.GetString(PendingLoginReturnUrl);

        HttpContext.Session.Remove(PendingLoginUser);
        HttpContext.Session.Remove(PendingLoginReturnUrl);

        TempData["Toast"] = "Welcome to NOVA! Your account has been verified.";

        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null, string accountType = "User")
    {
        if (User.Identity?.IsAuthenticated == true)
            return await AuthenticatedDestination();

        ViewBag.ReturnUrl = returnUrl;

        return View(new LoginInput
        {
            AccountType = accountType is "Admin" or "User" ? accountType : "User"
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginInput input, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;

        if (!ModelState.IsValid)
            return View(input);

        (ApplicationUser? User, Microsoft.AspNetCore.Identity.SignInResult Result, bool RequiresOtp) login;

        try
        {
            login = await _users.Login(input);
        }
        catch (InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty,
                "Email delivery is not configured. Please try again later.");
            return View(input);
        }
        catch (SmtpException)
        {
            ModelState.AddModelError(string.Empty,
                "We could not send your verification code. Please try again.");
            return View(input);
        }

        var (user, result, requiresOtp) = login;

        if (!result.Succeeded || user is null)
        {
            ModelState.AddModelError(string.Empty,
                "The username, password, or selected account type is incorrect.");
            return View(input);
        }

        if (requiresOtp)
        {
            HttpContext.Session.SetString(PendingLoginUser, user.Id);
            HttpContext.Session.SetString(PendingLoginRemember, input.RememberMe.ToString());
            HttpContext.Session.SetString(PendingLoginReturnUrl, returnUrl ?? "");

            return RedirectToAction(nameof(VerifyLoginCode));
        }

        TempData["Toast"] = "You are now signed in.";

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return await _users.IsInRole(user, "Admin")
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult VerifyLoginCode()
    {
        if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString(PendingLoginUser)))
            return RedirectToAction(nameof(Login));

        return View(new LoginOtpInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyLoginCode(LoginOtpInput input)
    {
        var userId = HttpContext.Session.GetString(PendingLoginUser);

        if (string.IsNullOrWhiteSpace(userId))
            return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid)
            return View(input);

        var rememberMe =
            bool.TryParse(HttpContext.Session.GetString(PendingLoginRemember), out var remember)
            && remember;

        if (!await _users.VerifyLoginOtp(userId, input.Code, rememberMe))
        {
            ModelState.AddModelError(nameof(input.Code),
                "The code is incorrect or has expired.");
            return View(input);
        }

        var returnUrl = HttpContext.Session.GetString(PendingLoginReturnUrl);

        HttpContext.Session.Remove(PendingLoginUser);
        HttpContext.Session.Remove(PendingLoginRemember);
        HttpContext.Session.Remove(PendingLoginReturnUrl);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        var user = await CurrentUser();

        return user is not null && await _users.IsInRole(user, "Admin")
            ? RedirectToAction("Index", "Admin")
            : RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult ForgotPassword() =>
        View(new ForgotPasswordInput());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        try
        {
            var emailSent = await _users.RequestPasswordReset(input.Email);

            if (!emailSent)
            {
                ModelState.AddModelError(nameof(input.Email),
                    "This email address is not registered for password recovery.");
                return View(input);
            }

            TempData["ResetEmail"] = input.Email.Trim();
            return RedirectToAction(nameof(VerifyPasswordResetCode));
        }
        catch (InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty,
                "Email delivery is not configured. Please try again later.");
        }
        catch (SmtpException)
        {
            ModelState.AddModelError(string.Empty,
                "We could not send a reset code. Please try again.");
        }

        return View(input);
    }

    [HttpGet]
    public IActionResult VerifyPasswordResetCode()
    {
        var email = TempData.Peek("ResetEmail") as string;

        return string.IsNullOrWhiteSpace(email)
            ? RedirectToAction(nameof(ForgotPassword))
            : View(new PasswordResetCodeInput { Email = email });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifyPasswordResetCode(PasswordResetCodeInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var reset = await _users.VerifyPasswordResetCode(input.Email, input.Code);

        if (reset is null || string.IsNullOrWhiteSpace(reset.Value.Token))
        {
            ModelState.AddModelError(nameof(input.Code),
                "The code is incorrect or has expired.");
            return View(input);
        }

        HttpContext.Session.SetString(PasswordResetUser, reset.Value.UserId);
        HttpContext.Session.SetString(PasswordResetToken, reset.Value.Token);

        return RedirectToAction(nameof(ResetPassword));
    }

    [HttpGet]
    public IActionResult ResetPassword()
    {
        if (string.IsNullOrWhiteSpace(HttpContext.Session.GetString(PasswordResetToken)))
            return RedirectToAction(nameof(ForgotPassword));

        return View(new ResetPasswordInput());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordInput input)
    {
        var userId = HttpContext.Session.GetString(PasswordResetUser);
        var token = HttpContext.Session.GetString(PasswordResetToken);

        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            return RedirectToAction(nameof(ForgotPassword));

        if (!ModelState.IsValid)
            return View(input);

        var result = await _users.ResetPassword(userId, token, input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(nameof(input.Password), error.Description);

            return View(input);
        }

        HttpContext.Session.Remove(PasswordResetUser);
        HttpContext.Session.Remove(PasswordResetToken);

        TempData["Toast"] = "Your password has been reset. Please sign in.";

        return RedirectToAction(nameof(Login));
    }

    [Authorize(Roles = "User"), HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await CurrentUser();

        if (user is null)
            return Challenge();

        return View(new ProfileInput
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Phone = user.PhoneNumber ?? string.Empty,
            Address = user.Address,
            City = user.City
        });
    }

    [Authorize(Roles = "User"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileInput input)
    {
        if (!ModelState.IsValid)
            return View(input);

        var user = await CurrentUser();

        if (user is null)
            return Challenge();

        var result = await _users.UpdateProfile(user, input);

        if (!result.Succeeded)
        {
            AddIdentityErrors(result.Errors, nameof(input.Email));
            return View(input);
        }

        TempData["Toast"] = "Your profile has been updated.";

        return RedirectToAction(nameof(Profile));
    }

    [Authorize(Roles = "User"), HttpGet]
    public async Task<IActionResult> MyOrders()
    {
        var user = await CurrentUser();

        if (user is null)
            return Challenge();

        var email = user.Email ?? string.Empty;

        var orders = _store.Orders()
            .Where(order =>
                order.CustomerId == user.Id ||
                (string.IsNullOrEmpty(order.CustomerId) &&
                 string.Equals(
                     order.Customer.Email,
                     email,
                     StringComparison.OrdinalIgnoreCase)))
            .ToList();

        return View(orders);
    }

    [Authorize(Roles = "User"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(string orderId)
    {
        var user = await CurrentUser();

        if (user is null)
            return Challenge();

        var email = user.Email ?? string.Empty;

        // Find only an order belonging to the currently signed-in customer.
        var order = _store.Orders().FirstOrDefault(order =>
            order.Id == orderId &&
            (order.CustomerId == user.Id ||
             (string.IsNullOrEmpty(order.CustomerId) &&
              string.Equals(
                  order.Customer?.Email,
                  email,
                  StringComparison.OrdinalIgnoreCase))));

        if (order is null)
        {
            TempData["Toast"] = "The order could not be found.";
            return RedirectToAction(nameof(MyOrders));
        }

        // Cancellation is allowed only before the order is shipped.
        var canCancel =
            string.Equals(order.Status, "New", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(order.Status, "Processing", StringComparison.OrdinalIgnoreCase);

        if (!canCancel)
        {
            TempData["Toast"] = "This order can no longer be cancelled.";
            return RedirectToAction(nameof(MyOrders));
        }

        _store.UpdateStatus(orderId, "Cancelled");

        TempData["Toast"] = "Your order has been cancelled successfully.";

        return RedirectToAction(nameof(MyOrders));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _users.SignOut();

        TempData["Toast"] = "You have been signed out.";

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private async Task<ApplicationUser?> CurrentUser() =>
        CurrentUserId is { Length: > 0 } userId
            ? await _users.FindById(userId)
            : null;

    private async Task<IActionResult> AuthenticatedDestination()
    {
        var user = await CurrentUser();

        if (user is not null && await _users.IsInRole(user, "Admin"))
            return RedirectToAction("Index", "Admin");

        return RedirectToAction(nameof(Profile));
    }

    private void AddIdentityErrors(
        IEnumerable<Microsoft.AspNetCore.Identity.IdentityError> errors,
        string fallbackKey)
    {
        foreach (var error in errors)
        {
            var key = error.Code.Contains("Email", StringComparison.OrdinalIgnoreCase)
                ? nameof(RegisterInput.Email)
                : error.Code.Contains("UserName", StringComparison.OrdinalIgnoreCase)
                    ? nameof(RegisterInput.UserName)
                    : error.Code.Contains("Password", StringComparison.OrdinalIgnoreCase)
                        ? nameof(RegisterInput.Password)
                        : fallbackKey;

            ModelState.AddModelError(key, error.Description);
        }
    }
}

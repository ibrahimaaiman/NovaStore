using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NovaStore.DataAccess.Models;
using NovaStore.DataAccess.Repositories;
using NovaStore.DataAccess.ViewModels;
using System.Security.Cryptography;
using System.Text;

namespace NovaStore.BusinessLogic.Services;

public sealed class UserService : IUserService
{
    private readonly IUserRepository _users;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IStoreService _store;
    private readonly IEmailSender _emailSender;
    private readonly IMemoryCache _cache;

    public UserService(IUserRepository users, UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager, IStoreService store,
        IEmailSender emailSender, IMemoryCache cache)
    {
        _users = users;
        _userManager = userManager;
        _signInManager = signInManager;
        _store = store;
        _emailSender = emailSender;
        _cache = cache;
    }

    public async Task<(ApplicationUser? User, IdentityResult Result)> Register(RegisterInput input)
    {
        var userName = input.UserName.Trim();
        var email = input.Email.Trim();

        if (await _users.FindByEmail(email) is not null)
            return (null, Failed("DuplicateEmail", "That email address is already registered."));

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            FullName = input.FullName.Trim(),
            PhoneNumber = input.Phone.Trim()
        };

        IdentityResult createResult;
        try
        {
            createResult = await _userManager.CreateAsync(user, input.Password);
        }
        catch (DbUpdateException)
        {
            if (await _users.FindByUserName(userName) is not null)
                return (null, Failed("DuplicateUserName", "That username is already in use."));
            if (await _users.FindByEmail(email) is not null)
                return (null, Failed("DuplicateEmail", "That email address is already registered."));
            throw;
        }
        if (!createResult.Succeeded)
            return (null, createResult);

        var roleResult = await _userManager.AddToRoleAsync(user, "User");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            return (null, roleResult);
        }

        var code = CreateOtp();
        var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        _cache.Set(RegistrationOtpKey(user.Id), CreateChallenge(code, confirmationToken), TimeSpan.FromMinutes(5));
        try
        {
            await _emailSender.SendAsync(user.Email!, "Your NOVA verification code", BuildOtpMessage(code));
        }
        catch
        {
            _cache.Remove(RegistrationOtpKey(user.Id));
            await _userManager.DeleteAsync(user);
            throw;
        }

        return (user, IdentityResult.Success);
    }

    public async Task<(ApplicationUser? User, SignInResult Result, bool RequiresOtp)> Login(LoginInput input)
    {
        var login = input.UserNameOrEmail.Trim();
        var user = login.Contains('@')
            ? await _users.FindByEmail(login)
            : await _users.FindByUserName(login);

        if (user is null)
            return (null, SignInResult.Failed, false);

        var passwordResult = await _signInManager.CheckPasswordSignInAsync(
            user,
            input.Password,
            lockoutOnFailure: true);
        if (!passwordResult.Succeeded)
            return (null, passwordResult, false);

        var assignedRole = await _userManager.IsInRoleAsync(user, input.AccountType);
        if (!assignedRole)
            return (null, SignInResult.Failed, false);

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            await _signInManager.SignInAsync(user, input.RememberMe);
            return (user, SignInResult.Success, false);
        }

        if (string.IsNullOrWhiteSpace(user.Email))
            return (null, SignInResult.Failed, false);

        var code = CreateOtp();
        _cache.Set(LoginOtpKey(user.Id), CreateChallenge(code), TimeSpan.FromMinutes(5));
        try
        {
            await _emailSender.SendAsync(user.Email, "Your NOVA login code", BuildOtpMessage(code));
        }
        catch
        {
            _cache.Remove(LoginOtpKey(user.Id));
            throw;
        }
        return (user, SignInResult.Success, true);
    }

    public async Task<bool> VerifyRegistrationOtp(string userId, string code)
    {
        var user = await _users.FindById(userId);
        if (user is null || !TryVerifyChallenge(RegistrationOtpKey(userId), code, out var challenge) ||
            string.IsNullOrWhiteSpace(challenge.ResetToken))
            return false;

        var confirmResult = await _userManager.ConfirmEmailAsync(user, challenge.ResetToken);
        if (!confirmResult.Succeeded)
            return false;

        await _signInManager.SignInAsync(user, isPersistent: false);
        return true;
    }

    public async Task<bool> VerifyLoginOtp(string userId, string code, bool rememberMe)
    {
        var user = await _users.FindById(userId);
        if (user is null || !VerifyChallenge(LoginOtpKey(userId), code))
            return false;

        await _signInManager.SignInAsync(user, rememberMe);
        return true;
    }

    public async Task<bool> RequestPasswordReset(string email)
    {
        var user = await _users.FindByEmail(email.Trim());
        if (user is null || string.IsNullOrWhiteSpace(user.Email) ||
            await _userManager.IsInRoleAsync(user, "Admin"))
            return false;

        var code = CreateOtp();
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        _cache.Set(ResetOtpKey(user.Id), CreateChallenge(code, token), TimeSpan.FromMinutes(5));
        try
        {
            await _emailSender.SendAsync(user.Email, "Your NOVA password reset code", BuildOtpMessage(code));
        }
        catch
        {
            _cache.Remove(ResetOtpKey(user.Id));
            throw;
        }

        return true;
    }

    public async Task<(string UserId, string Token)?> VerifyPasswordResetCode(string email, string code)
    {
        var user = await _users.FindByEmail(email.Trim());
        if (user is null || !TryVerifyChallenge(ResetOtpKey(user.Id), code, out var challenge))
            return null;

        return (user.Id, challenge.ResetToken ?? "");
    }

    public async Task<IdentityResult> ResetPassword(string userId, string token, string password)
    {
        var user = await _users.FindById(userId);
        return user is null
            ? IdentityResult.Failed(new IdentityError { Code = "UserNotFound", Description = "The account could not be found." })
            : await _userManager.ResetPasswordAsync(user, token, password);
    }

    public async Task<ApplicationUser?> FindById(string id) =>
        await _users.FindById(id);

    public async Task<bool> IsInRole(ApplicationUser user, string role) =>
        await _userManager.IsInRoleAsync(user, role);

    public async Task<IdentityResult> UpdateProfile(ApplicationUser user, ProfileInput input)
    {
        var email = input.Email.Trim();
        var existingUser = await _users.FindByEmail(email);
        if (existingUser is not null && existingUser.Id != user.Id)
            return Failed("DuplicateEmail", "That email address is already used by another account.");

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            IdentityResult emailResult;
            try
            {
                emailResult = await _userManager.SetEmailAsync(user, email);
            }
            catch (DbUpdateException)
            {
                var conflictingUser = await _users.FindByEmail(email);
                if (conflictingUser is not null && conflictingUser.Id != user.Id)
                    return Failed("DuplicateEmail", "That email address is already used by another account.");
                throw;
            }
            if (!emailResult.Succeeded)
                return emailResult;
        }

        user.FullName = input.FullName.Trim();
        user.Address = input.Address?.Trim();
        user.City = input.City?.Trim();
        var phoneResult = await _userManager.SetPhoneNumberAsync(user, input.Phone.Trim());
        if (!phoneResult.Succeeded)
            return phoneResult;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return updateResult;

        await _signInManager.RefreshSignInAsync(user);
        return IdentityResult.Success;
    }

    public async Task<bool> AddFavorite(string userId, int productId)
    {
        if (_store.Find(productId) is null)
            return false;

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return false;

        if (user.FavoriteProductIds.Contains(productId))
            return true;

        user.FavoriteProductIds = user.FavoriteProductIds.Append(productId).ToList();
        return (await _userManager.UpdateAsync(user)).Succeeded;
    }

    public async Task<bool> RemoveFavorite(string userId, int productId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return false;

        user.FavoriteProductIds = user.FavoriteProductIds
            .Where(favoriteId => favoriteId != productId)
            .ToList();
        return (await _userManager.UpdateAsync(user)).Succeeded;
    }

    public async Task SignOut() =>
        await _signInManager.SignOutAsync();

    private static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });

    private static string LoginOtpKey(string userId) => $"login-otp:{userId}";

    private static string RegistrationOtpKey(string userId) => $"registration-otp:{userId}";

    private static string ResetOtpKey(string userId) => $"reset-otp:{userId}";

    private static string CreateOtp() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    private static OtpChallenge CreateChallenge(string code, string? resetToken = null)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        return new OtpChallenge(salt, HashOtp(salt, code), resetToken, 0);
    }

    private bool VerifyChallenge(string key, string code) =>
        TryVerifyChallenge(key, code, out _);

    private bool TryVerifyChallenge(string key, string code, out OtpChallenge challenge)
    {
        challenge = default!;
        if (!_cache.TryGetValue(key, out OtpChallenge? saved) || saved is null || saved.Attempts >= 5)
        {
            _cache.Remove(key);
            return false;
        }

        if (CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(saved.CodeHash),
                Convert.FromBase64String(HashOtp(saved.Salt, code))))
        {
            _cache.Remove(key);
            challenge = saved;
            return true;
        }

        saved.Attempts++;
        _cache.Set(key, saved, TimeSpan.FromMinutes(5));
        return false;
    }

    private static string HashOtp(byte[] salt, string code) =>
        Convert.ToBase64String(SHA256.HashData(salt.Concat(Encoding.UTF8.GetBytes(code)).ToArray()));

    private static string BuildOtpMessage(string code) =>
        $"Your NOVA verification code is {code}. It expires in 5 minutes.";

    private sealed class OtpChallenge(byte[] salt, string codeHash, string? resetToken, int attempts)
    {
        public byte[] Salt { get; } = salt;
        public string CodeHash { get; } = codeHash;
        public string? ResetToken { get; } = resetToken;
        public int Attempts { get; set; } = attempts;
    }
}

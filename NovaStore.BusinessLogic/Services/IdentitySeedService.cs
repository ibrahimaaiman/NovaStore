using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NovaStore.DataAccess.Models;

namespace NovaStore.BusinessLogic.Services;

public sealed class IdentitySeedService
{
    private const string SharedAdminPasswordHash =
        "AQAAAAIAAYagAAAAEIZPUsiW1qODmBrCApT+q7o4B6ZegER0cZ/50duOr25fXSmCbrCACeT5gAyx48YpuA==";
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ILogger<IdentitySeedService> _logger;
    private readonly IStoreService _store;

    public IdentitySeedService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager,
        ILogger<IdentitySeedService> logger, IStoreService store)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _logger = logger;
        _store = store;
    }

    private static readonly string[] Roles = ["Admin", "User"];

    public async Task Seed()
    {
        foreach (var role in Roles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                var roleResult = await _roleManager.CreateAsync(new IdentityRole(role));
                EnsureSucceeded(roleResult, $"Could not create the {role} role.");
            }
        }

        var admin = await _userManager.FindByNameAsync("admin");
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = "admin",
                FullName = "NovaStore Admin",
                PasswordHash = SharedAdminPasswordHash
            };

            var userResult = await _userManager.CreateAsync(admin);
            EnsureSucceeded(userResult, "Could not create the default Admin account.");
        }
        else if (!string.Equals(admin.PasswordHash, SharedAdminPasswordHash, StringComparison.Ordinal))
        {
            admin.PasswordHash = SharedAdminPasswordHash;
            var updateResult = await _userManager.UpdateAsync(admin);
            EnsureSucceeded(updateResult, "Could not update the shared Admin account.");
        }

        if (admin is not null && !await _userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await _userManager.AddToRoleAsync(admin, "Admin");
            EnsureSucceeded(roleResult, "Could not assign the Admin role to the default account.");
        }

        await MigrateLegacyAccounts();
    }

    private async Task MigrateLegacyAccounts()
    {
        var customerIds = new Dictionary<int, string>();

        foreach (var account in _store.LegacyAccounts())
        {
            if (account.LegacyCustomerId is not int legacyId)
                continue;

            var email = account.Email ?? string.Empty;
            var user = await _userManager.FindByEmailAsync(email);
            user ??= await _userManager.Users
                .FirstOrDefaultAsync(existingUser => existingUser.LegacyCustomerId == legacyId);

            if (user is null)
            {
                var baseName = email.Split('@', 2)[0];
                if (string.IsNullOrWhiteSpace(baseName))
                    baseName = $"customer{legacyId}";

                var userName = baseName;
                var suffix = 0;
                while (await _userManager.FindByNameAsync(userName) is not null)
                {
                    suffix++;
                    userName = $"{baseName}{legacyId}{suffix}";
                }

                user = new ApplicationUser
                {
                    UserName = userName,
                    Email = email,
                    FullName = account.FullName,
                    PhoneNumber = account.PhoneNumber,
                    LegacyCustomerId = legacyId,
                    FavoriteProductIds = account.FavoriteProductIds.ToList(),
                    CreatedAt = account.CreatedAt,
                    PasswordHash = string.IsNullOrWhiteSpace(account.PasswordHash)
                        ? null
                        : account.PasswordHash
                };

                var createResult = await _userManager.CreateAsync(user);
                EnsureSucceeded(createResult, $"Could not migrate account {legacyId}.");
            }
            else if (user.LegacyCustomerId != legacyId)
            {
                var linkedUser = await _userManager.Users
                    .FirstOrDefaultAsync(existingUser =>
                        existingUser.LegacyCustomerId == legacyId);

                if (linkedUser is not null && linkedUser.Id != user.Id)
                {
                    _logger.LogWarning(
                        "Could not link legacy account {AccountId}; it is already linked to another Identity user.",
                        legacyId);
                }
                else
                {
                    user.LegacyCustomerId = legacyId;
                    var updateResult = await _userManager.UpdateAsync(user);
                    EnsureSucceeded(updateResult, $"Could not link account {legacyId}.");
                }
            }

            if (user.FavoriteProductIds.Count == 0 && account.FavoriteProductIds.Count > 0)
            {
                user.FavoriteProductIds = account.FavoriteProductIds.ToList();
                var favoritesResult = await _userManager.UpdateAsync(user);
                EnsureSucceeded(favoritesResult, $"Could not migrate favorites for account {legacyId}.");
            }

            if (!await _userManager.IsInRoleAsync(user, "Admin") &&
                !await _userManager.IsInRoleAsync(user, "User"))
            {
                var roleResult = await _userManager.AddToRoleAsync(user, "User");
                EnsureSucceeded(roleResult, $"Could not assign the User role to account {legacyId}.");
            }

            customerIds[legacyId] = user.Id;
        }

        _store.MigrateLegacyCustomerIds(customerIds);
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"{message} {string.Join(" ", result.Errors.Select(error => error.Description))}");
        }
    }
}

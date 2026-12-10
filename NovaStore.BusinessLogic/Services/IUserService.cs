using Microsoft.AspNetCore.Identity;
using NovaStore.DataAccess.Models;
using NovaStore.DataAccess.ViewModels;

namespace NovaStore.BusinessLogic.Services;

public interface IUserService
{
    Task<(ApplicationUser? User, IdentityResult Result)> Register(RegisterInput input);

    Task<(ApplicationUser? User, SignInResult Result, bool RequiresOtp)> Login(LoginInput input);

    Task<bool> VerifyLoginOtp(string userId, string code, bool rememberMe);

    Task<bool> RequestPasswordReset(string email);

    Task<(string UserId, string Token)?> VerifyPasswordResetCode(string email, string code);

    Task<bool> VerifyRegistrationOtp(string userId, string code);

    Task<IdentityResult> ResetPassword(string userId, string token, string password);

    Task<ApplicationUser?> FindById(string id);

    Task<bool> IsInRole(ApplicationUser user, string role);

    Task<IdentityResult> UpdateProfile(ApplicationUser user, ProfileInput input);

    Task<bool> AddFavorite(string userId, int productId);

    Task<bool> RemoveFavorite(string userId, int productId);

    Task SignOut();
}

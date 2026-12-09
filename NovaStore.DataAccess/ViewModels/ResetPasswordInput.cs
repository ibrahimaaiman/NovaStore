using System.ComponentModel.DataAnnotations;

namespace NovaStore.DataAccess.ViewModels;

public class ResetPasswordInput
{
    [Required]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters long.")]
    [RegularExpression(@"^(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[^a-zA-Z0-9\s]).+$",
        ErrorMessage = "Password must include a number, uppercase and lowercase letters, and a special character.")]
    public string Password { get; set; } = "";

    [Required, Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

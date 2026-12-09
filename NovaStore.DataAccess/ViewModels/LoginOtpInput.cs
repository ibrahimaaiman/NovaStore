using System.ComponentModel.DataAnnotations;

namespace NovaStore.DataAccess.ViewModels;

public class LoginOtpInput
{
    [Required]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "Enter the 6-digit code sent to your email.")]
    public string Code { get; set; } = "";
}

using System.ComponentModel.DataAnnotations;

namespace NovaStore.DataAccess.ViewModels;

public class ForgotPasswordInput
{
    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = "";
}

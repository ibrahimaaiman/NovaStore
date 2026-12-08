using System.ComponentModel.DataAnnotations;

namespace NovaStore.DataAccess.ViewModels;

public class ForgotPasswordInput
{
    [Required, StringLength(256)]
    public string UserName { get; set; } = "";
}

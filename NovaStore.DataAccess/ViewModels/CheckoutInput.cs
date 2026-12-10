using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;

namespace NovaStore.DataAccess.ViewModels;

public class CheckoutInput : IValidatableObject
{
    private static readonly HashSet<string> AllowedWalletProviders =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "Vodafone Cash",
            "Orange Cash",
            "Etisalat Cash",
            "WE Pay"
        };

    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(80, MinimumLength = 2,
        ErrorMessage = "Name must be between 2 and 80 characters.")]
    public string FullName { get; set; } = "";

    [StringLength(150)]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Please enter your phone number.")]
    [RegularExpression(@"^01[0125]\d{8}$",
        ErrorMessage = "Enter a valid Egyptian phone number.")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Please select your governorate.")]
    public string Governorate { get; set; } = "";

    [Required(ErrorMessage = "Please enter your delivery address.")]
    [StringLength(300)]
    public string Address { get; set; } = "";

    [StringLength(80)]
    public string City { get; set; } = "";

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Required(ErrorMessage = "Please select a valid payment method.")]
    public string PaymentMethod { get; set; } = "Cash";

    [StringLength(80)]
    [System.Text.Json.Serialization.JsonIgnore]
    public string? CardholderName { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? CardNumber { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? ExpiryMonth { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? ExpiryYear { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? CVV { get; set; }

    [StringLength(30)]
    public string? WalletProvider { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? WalletPhone { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext context)
    {
        if (PaymentMethod == "Card")
        {
            if (string.IsNullOrWhiteSpace(CardholderName) ||
                CardholderName.Trim().Length < 2 ||
                CardholderName.Trim().Length > 80)
            {
                yield return new ValidationResult(
                    "Enter a valid cardholder name.",
                    new[] { nameof(CardholderName) });
            }

            var number = new string(
                (CardNumber ?? "")
                .Where(char.IsDigit)
                .ToArray());

            if (number.Length != 16 ||
                !Regex.IsMatch(CardNumber ?? "", @"^[\d ]+$"))
            {
                yield return new ValidationResult(
                    "Card number must contain exactly 16 digits.",
                    new[] { nameof(CardNumber) });
            }

            if (!Regex.IsMatch(ExpiryMonth ?? "", @"^(0?[1-9]|1[0-2])$"))
            {
                yield return new ValidationResult(
                    "Enter a valid expiry month.",
                    new[] { nameof(ExpiryMonth) });
            }

            if (!Regex.IsMatch(ExpiryYear ?? "", @"^\d{2}$") ||
                !int.TryParse(ExpiryYear, out var year) ||
                year < DateTime.UtcNow.Year % 100)
            {
                yield return new ValidationResult(
                    "Enter a valid expiry year using two digits.",
                    new[] { nameof(ExpiryYear) });
            }
            else if (int.TryParse(ExpiryMonth, out var month) &&
                     year == DateTime.UtcNow.Year % 100 &&
                     month < DateTime.UtcNow.Month)
            {
                yield return new ValidationResult(
                    "This expiry date has passed.",
                    new[] { nameof(ExpiryMonth) });
            }

            if (!Regex.IsMatch(CVV ?? "", @"^\d{3}$"))
            {
                yield return new ValidationResult(
                    "CVV must contain exactly 3 digits.",
                    new[] { nameof(CVV) });
            }
        }
        else if (PaymentMethod == "Wallet")
        {
            if (string.IsNullOrWhiteSpace(WalletProvider) ||
                !AllowedWalletProviders.Contains(WalletProvider.Trim()))
            {
                yield return new ValidationResult(
                    "Please choose a wallet provider.",
                    new[] { nameof(WalletProvider) });
            }

            if (!Regex.IsMatch(
                WalletPhone ?? "",
                @"^01[0125]\d{8}$"))
            {
                yield return new ValidationResult(
                    "Enter a valid Egyptian wallet phone number.",
                    new[] { nameof(WalletPhone) });
            }
        }
        else if (PaymentMethod != "Cash")
        {
            yield return new ValidationResult(
                "Please select a valid payment method.",
                new[] { nameof(PaymentMethod) });
        }
    }
}

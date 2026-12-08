using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;

namespace NovaStore.DataAccess.ViewModels;

public class CheckoutInput : IValidatableObject
{
    private static readonly HashSet<string> AllowedGovernorates =
        new(StringComparer.Ordinal)
        {
            "Cairo",
            "Giza",
            "Qalyubia",
            "Alexandria",
            "Beheira",
            "Kafr El Sheikh",
            "Gharbia",
            "Monufia",
            "Dakahlia",
            "Damietta",
            "Sharqia",
            "Port Said",
            "Ismailia",
            "Suez",
            "North Sinai",
            "South Sinai",
            "Red Sea",
            "Matrouh",
            "Fayoum",
            "Beni Suef",
            "Minya",
            "Assiut",
            "Sohag",
            "Qena",
            "Luxor",
            "Aswan",
            "New Valley"
        };

    [Required(ErrorMessage = "Please enter your full name.")]
    [StringLength(80, MinimumLength = 2,
        ErrorMessage = "Name must be between 2 and 80 characters.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Please enter your email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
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

    [Required(ErrorMessage = "Please enter your city.")]
    [StringLength(80)]
    public string City { get; set; } = "";

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Required]
    public string PaymentMethod { get; set; } = "Cash";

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

    public string? WalletProvider { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public string? WalletPhone { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext context)
    {
        if (string.IsNullOrWhiteSpace(Governorate) ||
            !AllowedGovernorates.Contains(Governorate))
        {
            yield return new ValidationResult(
                "Please select a valid governorate.",
                new[] { nameof(Governorate) });
        }

        if (PaymentMethod == "Card")
        {
            if (string.IsNullOrWhiteSpace(CardholderName) ||
                CardholderName.Trim().Length < 2)
            {
                yield return new ValidationResult(
                    "Enter the cardholder name.",
                    new[] { nameof(CardholderName) });
            }

            var number = new string(
                (CardNumber ?? "")
                .Where(char.IsDigit)
                .ToArray());

            if (number.Length != 16)
            {
                yield return new ValidationResult(
                    "Card number must contain exactly 16 digits.",
                    new[] { nameof(CardNumber) });
            }

            if (!int.TryParse(ExpiryMonth, out var month) ||
                month < 1 || month > 12)
            {
                yield return new ValidationResult(
                    "Enter a valid expiry month.",
                    new[] { nameof(ExpiryMonth) });
            }

            if (!int.TryParse(ExpiryYear, out var year) ||
                year < DateTime.UtcNow.Year % 100)
            {
                yield return new ValidationResult(
                    "Enter a valid expiry year.",
                    new[] { nameof(ExpiryYear) });
            }
            else if (year == DateTime.UtcNow.Year % 100 &&
                     int.TryParse(ExpiryMonth, out month) &&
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
            if (!new[]
                {
                    "Vodafone Cash",
                    "Orange Cash",
                    "Etisalat Cash",
                    "WE Pay"
                }.Contains(WalletProvider))
            {
                yield return new ValidationResult(
                    "Please choose a wallet provider.",
                    new[] { nameof(WalletProvider) });
            }

            if (!Regex.IsMatch(
                WalletPhone ?? "", @"^01[0125]\d{8}$"))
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

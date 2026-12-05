
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;

namespace NovaStore.DataAccess.ViewModels;

public class CheckoutInput : IValidatableObject
{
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

            bool validMonth =
                int.TryParse(ExpiryMonth, out var month) &&
                month >= 1 && month <= 12;

            if (!validMonth)
            {
                yield return new ValidationResult(
                    "Enter a month between 1 and 12.",
                    new[] { nameof(ExpiryMonth) });
            }

            int year = 0;

            bool validYear =
                Regex.IsMatch(ExpiryYear ?? "", @"^\d{2}$") &&
                int.TryParse(ExpiryYear, out year);

            if (!validYear)
            {
                yield return new ValidationResult(
                    "Enter the year using two digits.",
                    new[] { nameof(ExpiryYear) });
            }
            else if (validMonth)
            {
                int fullYear = 2000 + year;
                var today = DateTime.Today;

                if (fullYear < today.Year ||
                    (fullYear == today.Year &&
                     month < today.Month))
                {
                    yield return new ValidationResult(
                        "Card has expired. Please use a valid card.",
                        new[] { nameof(ExpiryYear) });
                }
            }

            if (!Regex.IsMatch(CVV ?? "", @"^\d{3,4}$"))
            {
                yield return new ValidationResult(
                    "Enter a valid CVV format.",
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

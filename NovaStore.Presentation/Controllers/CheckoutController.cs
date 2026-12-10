@model CheckoutInput

@{
    ViewData["Title"] = "Checkout";
    var lines = (List<CartDisplay>)ViewBag.Lines;
    var sub = lines.Sum(x => x.Total);
}

<style>
    .checkout-form .field {
        display: flex;
        flex-direction: column;
        gap: 8px;
        margin-bottom: 18px;
    }

    .checkout-form .field label {
        font-weight: 600;
        color: var(--text-main);
    }

    .checkout-form .field input,
    .checkout-form .field select,
    .checkout-form .field textarea {
        width: 100%;
        padding: 14px;
        border: 1px solid var(--border-main);
        border-radius: 5px;
        background: var(--input-bg);
        color: var(--text-main);
        outline: none;
        font: inherit;
    }

    .checkout-form .field select option,
    .checkout-form .field select optgroup {
        background: var(--surface-bg);
        color: var(--text-main);
    }

    .checkout-form .field input:focus,
    .checkout-form .field select:focus,
    .checkout-form .field textarea:focus {
        border-color: #9bc646;
    }

    .checkout-form .field input.invalid,
    .checkout-form .field select.invalid {
        border-color: #d9534f;
    }

    .field-error {
        color: #c0392b;
        font-size: 13px;
        min-height: 0;
    }

    html[data-theme="dark"] .field-error {
        color: #ff8a7a;
    }

    .field-error:empty {
        display: none;
    }

    .payment-fields {
        margin-top: 20px;
    }

    .payment-notice {
        margin: 22px 0;
        padding: 15px;
        background: var(--card-bg);
        color: var(--text-main);
        border: 1px solid var(--border-main);
        border-radius: 5px;
    }

    .payment-notice b {
        color: var(--text-main);
    }

    .payment-notice p {
        margin: 5px 0 0;
        font-size: 13px;
        color: var(--muted);
    }

    .checkout-form .form-grid {
        gap: 18px;
    }
</style>

<section class="page-banner">
    <div class="container">
        <div class="eyebrow" data-i18n="almostThere">ALMOST THERE</div>
        <h1>
            <span data-i18n="checkoutHeadingFirst">Make it</span>
            <em data-i18n="yours">yours.</em>
        </h1>
        <p data-i18n="checkoutDescription">Just a few details and you're all set.</p>
    </div>
</section>

<div class="container checkout-layout">

    <form asp-action="Index"
          method="post"
          class="checkout-form"
          id="checkoutForm"
          novalidate>

        <h2 data-i18n="shippingInformation">Shipping information</h2>

        <div class="form-grid">

            <div class="field">
                <label asp-for="FullName" data-i18n="fullName">Full name</label>
                <input asp-for="FullName"
                       placeholder="Your full name"
                       data-i18n-placeholder="yourFullName" />
                <span asp-validation-for="FullName" class="field-error"></span>
            </div>

            <div class="field">
                <label asp-for="Phone" data-i18n="phoneNumber">Phone number</label>
                <input asp-for="Phone"
                       placeholder="01xxxxxxxxx"
                       data-i18n-placeholder="phonePlaceholder"
                       inputmode="numeric" />
                <span asp-validation-for="Phone" class="field-error"></span>
            </div>

            <div class="field">
                <label asp-for="Governorate" data-i18n="governorateLabel">Governorate</label>

                <select asp-for="Governorate" id="Governorate">
                    <option value="" data-i18n="selectGovernorate">Choose your governorate</option>

                    <optgroup label="50 EGP - Cairo Region" data-i18n-label="shippingCairoRegion">
                        <option value="Cairo" data-i18n="governorateCairo">Cairo</option>
                        <option value="Giza" data-i18n="governorateGiza">Giza</option>
                        <option value="Qalyubia" data-i18n="governorateQalyubia">Qalyubia</option>
                    </optgroup>

                    <optgroup label="70 EGP - Upper Egypt" data-i18n-label="shippingUpperEgypt">
                        <option value="Alexandria" data-i18n="governorateAlexandria">Alexandria</option>
                        <option value="Beheira" data-i18n="governorateBeheira">Beheira</option>
                        <option value="Kafr El Sheikh" data-i18n="governorateKafrElSheikh">Kafr El Sheikh</option>
                        <option value="Gharbia" data-i18n="governorateGharbia">Gharbia</option>
                        <option value="Monufia" data-i18n="governorateMonufia">Monufia</option>
                        <option value="Dakahlia" data-i18n="governorateDakahlia">Dakahlia</option>
                        <option value="Damietta" data-i18n="governorateDamietta">Damietta</option>
                        <option value="Sharqia" data-i18n="governorateSharqia">Sharqia</option>
                        <option value="Port Said" data-i18n="governoratePortSaid">Port Said</option>
                        <option value="Ismailia" data-i18n="governorateIsmailia">Ismailia</option>
                        <option value="Suez" data-i18n="governorateSuez">Suez</option>
                        <option value="North Sinai" data-i18n="governorateNorthSinai">North Sinai</option>
                        <option value="South Sinai" data-i18n="governorateSouthSinai">South Sinai</option>
                        <option value="Matrouh" data-i18n="governorateMatrouh">Matrouh</option>
                        <option value="Red Sea" data-i18n="governorateRedSea">Red Sea</option>
                    </optgroup>

                    <optgroup label="80 EGP - Other Governorates" data-i18n-label="shippingOtherGovernorates">
                        <option value="Fayoum" data-i18n="governorateFayoum">Fayoum</option>
                        <option value="Beni Suef" data-i18n="governorateBeniSuef">Beni Suef</option>
                        <option value="Minya" data-i18n="governorateMinya">Minya</option>
                        <option value="Assiut" data-i18n="governorateAssiut">Assiut</option>
                        <option value="Sohag" data-i18n="governorateSohag">Sohag</option>
                        <option value="Qena" data-i18n="governorateQena">Qena</option>
                        <option value="Luxor" data-i18n="governorateLuxor">Luxor</option>
                        <option value="Aswan" data-i18n="governorateAswan">Aswan</option>
                        <option value="New Valley" data-i18n="governorateNewValley">New Valley</option>
                    </optgroup>
                </select>

                <span asp-validation-for="Governorate" class="field-error"></span>
            </div>

            <div class="field wide">
                <label asp-for="Address" data-i18n="deliveryAddress">Delivery address</label>
                <input asp-for="Address"
                       placeholder="Street, building, apartment"
                       data-i18n-placeholder="addressPlaceholder" />
                <span asp-validation-for="Address" class="field-error"></span>
            </div>

        </div>

        <h2 data-i18n="paymentMethod">Payment method</h2>

        <div class="field">
            <label asp-for="PaymentMethod" data-i18n="choosePaymentMethod">
                Choose payment method
            </label>

            <select asp-for="PaymentMethod" id="paymentMethod">
                <option value="Cash" data-i18n="cashOnDelivery">Cash on delivery</option>
                <option value="Card" data-i18n="creditDebitCard">Credit / Debit Card</option>
                <option value="Wallet" data-i18n="mobileWallet">Mobile Wallet</option>
            </select>

            <span asp-validation-for="PaymentMethod" class="field-error"></span>
        </div>

        <div id="cardFields" class="payment-fields" style="display:none;">
            <div class="form-grid">

                <div class="field wide">
                    <label asp-for="CardholderName" data-i18n="cardholderName">Cardholder name</label>
                    <input asp-for="CardholderName"
                           placeholder="Enter cardholder name"
                           data-i18n-placeholder="cardholderPlaceholder" />
                    <span asp-validation-for="CardholderName" class="field-error"></span>
                </div>

                <div class="field wide">
                    <label asp-for="CardNumber" data-i18n="cardNumber">Card number</label>
                    <input asp-for="CardNumber"
                           placeholder="XXXX XXXX XXXX XXXX"
                           inputmode="numeric"
                           autocomplete="off" />
                    <span asp-validation-for="CardNumber" class="field-error"></span>
                </div>

                <div class="field">
                    <label asp-for="ExpiryMonth" data-i18n="expiryMonth">Expiry month</label>
                    <input asp-for="ExpiryMonth" placeholder="MM" inputmode="numeric" />
                    <span asp-validation-for="ExpiryMonth" class="field-error"></span>
                </div>

                <div class="field">
                    <label asp-for="ExpiryYear" data-i18n="expiryYear">Expiry year</label>
                    <input asp-for="ExpiryYear" placeholder="YY" inputmode="numeric" />
                    <span asp-validation-for="ExpiryYear" class="field-error"></span>
                </div>

                <div class="field">
                    <label asp-for="CVV">CVV</label>
                    <input asp-for="CVV"
                           type="password"
                           placeholder="XXX"
                           inputmode="numeric"
                           autocomplete="off" />
                    <span asp-validation-for="CVV" class="field-error"></span>
                </div>

            </div>
        </div>

        <div id="walletFields" class="payment-fields" style="display:none;">
            <div class="form-grid">

                <div class="field wide">
                    <label asp-for="WalletProvider" data-i18n="walletProvider">Wallet provider</label>

                    <select asp-for="WalletProvider">
                        <option value="" data-i18n="chooseWallet">Choose wallet</option>
                        <option value="Vodafone Cash">Vodafone Cash</option>
                        <option value="Orange Cash">Orange Cash</option>
                        <option value="Etisalat Cash">Etisalat Cash</option>
                        <option value="WE Pay">WE Pay</option>
                    </select>

                    <span asp-validation-for="WalletProvider" class="field-error"></span>
                </div>

                <div class="field wide">
                    <label asp-for="WalletPhone" data-i18n="walletPhone">Wallet phone number</label>
                    <input asp-for="WalletPhone"
                           type="tel"
                           placeholder="01 xxx xxx xxx"
                           inputmode="numeric"
                           maxlength="11"
                           minlength="11"
                           autocomplete="tel-national" />
                    <span asp-validation-for="WalletPhone" class="field-error"></span>
                </div>

            </div>
        </div>

        <div class="payment-notice">
            <b data-i18n="onlinePaymentsNotice">Online payments are not processed</b>
            <p data-i18n="paymentDisclaimer">
                This sample store does not process real payments.
                No actual payment will be made.
            </p>
        </div>

        <button type="submit" class="btn btn-dark full" data-i18n="placeOrder">
            Place order ↗
        </button>

    </form>

    <aside class="summary"
           id="checkoutSummary"
           data-subtotal="@sub.ToString(System.Globalization.CultureInfo.InvariantCulture)">

        <h3 data-i18n="yourOrder">Your order</h3>

        @foreach (var item in lines)
        {
            <div class="checkout-line">
                <img src="@item.Product.Image" alt="@item.Product.Name" />

                <span>
                    @item.Product.Name
                    <small>
                        <span data-i18n="quantityShort">Qty:</span>
                        @item.Quantity
                    </small>
                </span>

                <b>
                    @item.Total.ToString("N2")
                    <span data-i18n="currencyLabel">EGP</span>
                </b>
            </div>
        }

        <div>
            <span data-i18n="subtotal">Subtotal</span>
            <b>
                @sub.ToString("N2")
                <span data-i18n="currencyLabel">EGP</span>
            </b>
        </div>

        <div>
            <span data-i18n="shipping">Shipping</span>
            <b id="shippingDisplay" data-i18n="selectGovernorate">Select governorate</b>
        </div>

        <div class="summary-total">
            <span data-i18n="total">Total</span>
            <b>
                <span id="checkoutTotal">@sub.ToString("N2")</span>
                <span data-i18n="currencyLabel">EGP</span>
            </b>
        </div>

    </aside>

</div>

<script>
    const form = document.getElementById("checkoutForm");
    const paymentMethod = document.getElementById("paymentMethod");
    const cardFields = document.getElementById("cardFields");
    const walletFields = document.getElementById("walletFields");

    const summary = document.getElementById("checkoutSummary");
    const subtotal = Number(summary.dataset.subtotal);
    const checkoutTotal = document.getElementById("checkoutTotal");

    const governorateSelect = document.getElementById("Governorate");
    const shippingDisplay = document.getElementById("shippingDisplay");

    const cardNumberInput = document.getElementById("CardNumber");
    const cvvInput = document.getElementById("CVV");
    const expiryMonthInput = document.getElementById("ExpiryMonth");
    const expiryYearInput = document.getElementById("ExpiryYear");
    const walletPhoneInput = document.getElementById("WalletPhone");

    function getCurrentDictionary() {
        const language = document.documentElement.lang || "en";
        return window.translations?.[language] || window.translations?.en || {};
    }

    function updateShipping() {
        const rates = {
            "Cairo": 50,
            "Giza": 50,
            "Qalyubia": 50,

            "Alexandria": 70,
            "Beheira": 70,
            "Kafr El Sheikh": 70,
            "Gharbia": 70,
            "Monufia": 70,
            "Dakahlia": 70,
            "Damietta": 70,
            "Sharqia": 70,
            "Port Said": 70,
            "Ismailia": 70,
            "Suez": 70,
            "North Sinai": 70,
            "South Sinai": 70,
            "Matrouh": 70,
            "Red Sea": 70,

            "Fayoum": 80,
            "Beni Suef": 80,
            "Minya": 80,
            "Assiut": 80,
            "Sohag": 80,
            "Qena": 80,
            "Luxor": 80,
            "Aswan": 80,
            "New Valley": 80
        };

        const dictionary = getCurrentDictionary();
        const rate = rates[governorateSelect.value] || 0;
        let shipping = 0;

        if (subtotal >= 1500) {
            shippingDisplay.textContent = dictionary.freeShipping || "FREE";
        }
        else if (rate > 0) {
            shipping = rate;
            shippingDisplay.textContent = rate.toFixed(2) + " EGP";
        }
        else {
            shippingDisplay.textContent =
                dictionary.selectGovernorate || "Select governorate";
        }

        const total = subtotal + shipping;

        checkoutTotal.textContent = total.toLocaleString("en-US", {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });
    }

    governorateSelect.addEventListener("change", updateShipping);
    updateShipping();

    document.addEventListener("languageChanged", updateShipping);

    function updatePaymentFields() {
        cardFields.style.display =
            paymentMethod.value === "Card" ? "block" : "none";

        walletFields.style.display =
            paymentMethod.value === "Wallet" ? "block" : "none";
    }

    paymentMethod.addEventListener("change", updatePaymentFields);
    updatePaymentFields();

    cardNumberInput.addEventListener("input", function () {
        const digits = this.value.replace(/\D/g, "").slice(0, 16);
        this.value = digits.match(/.{1,4}/g)?.join(" ") || "";
    });

    cvvInput.addEventListener("input", function () {
        this.value = this.value.replace(/\D/g, "").slice(0, 3);
    });

    [expiryMonthInput, expiryYearInput].forEach((input) => {
        input.addEventListener("input", function () {
            this.value = this.value.replace(/\D/g, "").slice(0, 2);
        });
    });

    walletPhoneInput.addEventListener("input", function () {
        this.value = this.value.replace(/\D/g, "").slice(0, 11);
    });

    function showError(input, message) {
        const field = input.closest(".field");
        const error = field.querySelector(".field-error");

        input.classList.add("invalid");
        error.textContent = message;
    }

    function clearError(input) {
        const field = input.closest(".field");

        if (!field) return;

        const error = field.querySelector(".field-error");

        input.classList.remove("invalid");
        error.textContent = "";
    }

    function checkRequired(id, message) {
        const input = document.getElementById(id);

        if (!input.value.trim()) {
            showError(input, message);
            return false;
        }

        clearError(input);
        return true;
    }

    form.addEventListener("submit", function (event) {
        let valid = true;

        const name = document.getElementById("FullName");
        const phone = document.getElementById("Phone");

        valid = checkRequired("FullName", "Please enter your full name.") && valid;
        valid = checkRequired("Phone", "Please enter your phone number.") && valid;
        valid = checkRequired("Governorate", "Please select your governorate.") && valid;
        valid = checkRequired("Address", "Please enter your delivery address.") && valid;

        if (name.value.trim() && name.value.trim().length < 2) {
            showError(name, "Name must be at least 2 characters.");
            valid = false;
        }

        if (phone.value.trim() &&
            !/^01[0125]\d{8}$/.test(phone.value)) {
            showError(phone, "Enter a valid Egyptian phone number.");
            valid = false;
        }

        if (paymentMethod.value === "Card") {
            const cardholder = document.getElementById("CardholderName");
            const month = document.getElementById("ExpiryMonth");
            const year = document.getElementById("ExpiryYear");

            if (!cardholder.value.trim() ||
                cardholder.value.trim().length < 2) {
                showError(cardholder, "Enter the cardholder name.");
                valid = false;
            } else clearError(cardholder);

            const cardDigits = cardNumberInput.value.replace(/\D/g, "");

            if (cardDigits.length !== 16) {
                showError(cardNumberInput, "Card number must contain exactly 16 digits.");
                valid = false;
            } else clearError(cardNumberInput);

            if (!/^(0?[1-9]|1[0-2])$/.test(month.value)) {
                showError(month, "Enter a month between 1 and 12.");
                valid = false;
            } else clearError(month);

            if (!/^\d{2}$/.test(year.value)) {
                showError(year, "Enter the year using two digits.");
                valid = false;
            } else clearError(year);

            if (!/^\d{3}$/.test(cvvInput.value)) {
                showError(cvvInput, "CVV must contain exactly 3 digits.");
                valid = false;
            } else clearError(cvvInput);
        }

        if (paymentMethod.value === "Wallet") {
            const provider = document.getElementById("WalletProvider");
            const walletPhone = document.getElementById("WalletPhone");

            if (!provider.value) {
                showError(provider, "Please choose a wallet provider.");
                valid = false;
            } else clearError(provider);

            if (!/^01[0125]\d{8}$/.test(walletPhone.value)) {
                showError(
                    walletPhone,
                    "Enter a valid 11-digit Egyptian wallet number starting with 01."
                );
                valid = false;
            } else clearError(walletPhone);
        }

        if (!valid) {
            event.preventDefault();

            const firstError = form.querySelector(".invalid");

            if (firstError) {
                firstError.focus();
            }
        }
    });

    form.querySelectorAll("input, select").forEach(input => {
        input.addEventListener("input", () => clearError(input));
        input.addEventListener("change", () => clearError(input));
    });
</script>

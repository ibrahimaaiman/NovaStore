# Nova Store

Nova Store is a .NET 10 ASP.NET Core MVC e-commerce application arranged as a three-project solution:

* `NovaStore.Presentation` contains the MVC controllers, Razor views, static assets, configuration, session cart, and application startup.

* `NovaStore.BusinessLogic` contains store and user service interfaces and implementations.

* `NovaStore.DataAccess` contains the shared Identity and store EF Core context, SQL Server repositories, and the product, category, customer, cart, and order models.

Dependency direction is `Presentation → BusinessLogic → DataAccess`. Open `NovaStore.slnx` or run `dotnet run --project NovaStore.Presentation`.

## Existing functionality

The storefront supports product browsing, search, category filtering, sorting, product details, cart updates, checkout, customer registration/login/profile, and order history. The admin area supports product CRUD, product details, category management, and order status updates. Authentication uses ASP.NET Core Identity with SQL Server and the `Admin`/`User` roles. All Admin routes require the `Admin` role.

Products, categories, carts, orders, Identity users, password hashes, and roles are stored in the shared SQL Server database through `ApplicationDbContext`. Product, category, and order JSON files are imported once when their matching SQL tables are empty, to preserve existing store data; normal store reads and writes use SQL Server. Existing JSON customer accounts are imported into Identity and linked to their legacy customer IDs. Product reviews remain in `App_Data/reviews.json`, and guest carts remain in ASP.NET Core session. Signed-in customer carts are stored in SQL Server. New passwords are stored only by Identity. The source JSON files are left untouched during migration.

`ApplicationDbContext` contains both the Identity tables and store tables. EF Core migrations create or update the schema, and startup applies pending migrations. The default connection string is `ConnectionStrings:DefaultConnection` in `NovaStore.Presentation/appsettings.json`; it targets the `NovaStore` database on the local SQL Server instance. Change that setting for another SQL Server instance.

## Run

Install the .NET 10 SDK and SQL Server (the configured default instance is `.`), then run:

```
dotnet restore NovaStore.slnx
dotnet build NovaStore.slnx
dotnet run --project NovaStore.Presentation

```

Checkout supports cash on delivery and records card or wallet selections without processing online payments. Product images use Unsplash URLs.

At startup, the seeder creates the `admin` account and assigns the Admin role if needed. Its password hash is stored in the project; the password itself is not stored in source files or as plain text in the database. Admin sign-in skips email OTP because this shared account has no email address.

New customer registration sends a 6-digit email verification code before signing in. Customer login and password reset also send 6-digit codes; password reset looks up the account by email. Gmail SMTP is used by default. Configure a Gmail address and a Google App Password in User Secrets (never commit credentials):

```
dotnet user-secrets set "Email:Smtp:Username" "your-address@gmail.com" --project NovaStore.Presentation
dotnet user-secrets set "Email:Smtp:Password" "your-google-app-password" --project NovaStore.Presentation
```

The sender address defaults to the Gmail username. Optional overrides are `Email:Smtp:Host` (default `smtp.gmail.com`), `Email:Smtp:Port` (default `587`), `Email:Smtp:FromAddress`, and `Email:Smtp:EnableSsl` (default `true`). Gmail SMTP requires authentication; Google App Passwords require 2-Step Verification. Create an App Password in your Google Account and use that instead of your regular Gmail password. See [Google's App Password instructions](https://support.google.com/accounts/answer/185833).

The code expires after five minutes. Checkout requires a signed-in account and collects only the customer's name, phone number, delivery address, and payment selection. Shipping is a flat 80 EGP below the free-shipping threshold.

## Project Roadmap (DEPI — Full Stack .NET)

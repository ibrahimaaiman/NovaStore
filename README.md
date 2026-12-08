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

Customer login and password reset send 6-digit codes through SMTP. Configure the provider per environment using these environment variables or User Secrets; do not commit credentials:

- `Email__Smtp__Host`
- `Email__Smtp__Port` (defaults to `587`)
- `Email__Smtp__Username`
- `Email__Smtp__Password`
- `Email__Smtp__FromAddress`
- `Email__Smtp__EnableSsl` (defaults to `true`)

The code expires after five minutes. Checkout requires a signed-in account and collects only the customer's name, phone number, delivery address, and payment selection. Shipping is a flat 80 EGP below the free-shipping threshold.

## Project Roadmap (DEPI — Full Stack .NET)

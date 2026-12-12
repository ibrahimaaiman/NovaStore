# NovaStore

**Bilingual e-commerce web application with multi-step OTP security and regional delivery estimation**

NovaStore is an ASP.NET Core MVC web application that connects customers and store administrators. It supports bilingual product discovery (English and Arabic), customer wishlists, interactive product reviews, persistent shopping carts, checkout and payment workflows, automated email notifications, and region-based delivery estimation.

## The problem

Online shoppers often struggle with unclear delivery timelines across different governorates, lack of bilingual product details, and insecure account workflows. Meanwhile, store administrators need organized tools to manage products, categories, inventory, and order notifications without operational friction.

## Project goals

- Provide a smooth, bilingual (Arabic & English) storefront for discovering products and managing carts and wishlists.
- Secure customer and admin accounts using ASP.NET Core Identity with email-based OTP verification.
- Automate delivery time and shipping estimation based on Egyptian governorates.
- Give administrators full control over product catalogs, categories, and store inventory.
- Deliver automated order confirmation and OTP notifications via SMTP.

## Core features

### Customer

- Browse and filter products by category and search queries with bilingual descriptions.
- View detailed product specifications, stock availability, and customer star ratings.
- Add or remove items from a personal wishlist (Favorites) and submit product reviews.
- Manage a persistent shopping cart, complete checkout, and track order history and expected delivery dates.

### Administrator

- Manage store products (create, update, delete, and view details) with English and Arabic descriptions.
- Manage product categories and catalog organization.
- Access protected administrative routes restricted by role-based authorization (`Admin`).

### Notifications and shipping workflow

- Gmail SMTP email notifications for registration verification codes, login OTPs, password resets, and order confirmations.
- Region-based delivery estimator calculating expected delivery dates across Greater Cairo (1 day), Lower Egypt & Canal cities (3 days), Upper Egypt (4 days), and Border governorates (5 days).
- Simulated payment processing service integrated into the checkout pipeline.

## Technology stack

- C# and .NET
- ASP.NET Core MVC and Razor Views
- Entity Framework Core
- SQL Server
- ASP.NET Core Identity
- Gmail SMTP (`System.Net.Mail`)
- HTML5, CSS3, JavaScript, and Bootstrap 5

## Architecture

The solution uses a layered 3-tier structure:

```text
Browser
  -> NovaStore.Presentation   MVC views, controllers, view models, static assets
  -> NovaStore.BusinessLogic  Application services, payment, shipping, and email workflows
  -> NovaStore.DataAccess     Entities, repositories (EF Core & JSON), migrations
  -> SQL Server
```

## Requirements

- Windows, macOS, or Linux development environment
- .NET SDK (8.0 or later)
- SQL Server or SQL Server LocalDB
- Git
- Entity Framework Core command-line tools, for applying migrations

## Setup and run

Open a terminal at the repository root, then move to the solution folder:

```bash
cd NovaStore-master
```

Restore packages and build the solution:

```bash
dotnet restore
dotnet build
```

Configure the database connection using the connection-string key expected by `NovaStore.Presentation` in `appsettings.json` or User Secrets. Do not commit credentials. Then apply the existing EF Core migrations:

```bash
dotnet ef database update --project NovaStore.DataAccess --startup-project NovaStore.Presentation
```

Run the web application:

```bash
dotnet run --project .\NovaStore.Presentation\NovaStore.Presentation.csproj
```

Open the local URL printed in the terminal (for example, `http://localhost:5000` or `https://localhost:5001`). On initial startup, `IdentitySeedService` and `StoreDataSeedService` automatically seed default roles, an administrator account, categories, and initial store products.

## Optional local configuration

Use .NET User Secrets for local credentials. From the solution folder, initialize secrets for the presentation project if needed:

```bash
dotnet user-secrets init --project NovaStore.Presentation
```

Set your local connection string and Gmail SMTP credentials with your own values:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your-sql-server-connection-string>" --project NovaStore.Presentation
dotnet user-secrets set "SmtpSettings:SenderEmail" "<your-email-address>" --project NovaStore.Presentation
dotnet user-secrets set "SmtpSettings:SenderPassword" "<your-gmail-app-password>" --project NovaStore.Presentation
```

Never put real passwords, app passwords, API keys, or connection-string credentials in this README or in committed configuration files.

## Repository structure

```text
NovaStore-master/
  NovaStore.DataAccess/      Data layer, repositories, and EF Core migrations
  NovaStore.BusinessLogic/   Application services, shipping, payment, and email rules
  NovaStore.Presentation/    ASP.NET Core MVC web application and Razor views
  Docs/                      API documentation
  NovaStore.sql              Database SQL script
  NovaStore_Analysis_with_ERD.docx  System analysis and ER diagrams
```

## Team contributions

- **Mohamed Ragab**: Authentication, login/registration flows, OTP verification, and Identity management.
- **Ahmed Reda**: Customer wishlist (Favorites), product details and reviews, and SMTP email/order notifications.
- **Maria**: Shopping cart workflows and category management.
- **Merola**: Checkout pipeline and payment service integration.
- **Ibrahim & John**: Admin dashboard, product CRUD operations, and role-based authorization.

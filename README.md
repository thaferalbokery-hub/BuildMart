# BuildMart

**BuildMart** is a production-quality **ASP.NET Core MVC (.NET 9)** e-commerce and
inventory management system for a building-materials supplier — cement, steel, bricks,
timber, paints, plumbing, electrical, tools, insulation and tiles.

It ships with a customer storefront and a role-protected administration back office,
built on Entity Framework Core (Code-First) over SQL Server with ASP.NET Core Identity.

---

## Highlights

**Storefront**
- Home page with hero, category grid, featured products, best sellers, brands and customer reviews
- Product catalogue with keyword search, category/brand/price/unit/stock filters, sorting and pagination
- Product details with image gallery, tags, stock badge, reviews and related products
- Registration, login, profile management, change/forgot/reset password
- Persistent shopping cart with live stock validation
- Checkout, order confirmation, order history, order tracking and cancellation
- Wishlist with move-to-cart
- Verified-purchase reviews with moderation

**Administration (`/Admin`, requires the `Admin` role)**
- Dashboard: live KPI cards, 14-day sales trend, orders by status, stock alerts
- Full CRUD for products (including a multi-image gallery), categories and brands
- Inventory management with quick and detailed stock updates
- Order management with order-status and payment-status transitions
- Customer management with activate/deactivate
- Review moderation (approve, unpublish, delete)
- Four database-driven reports: Sales, Products, Customers, Orders

---

## Technology

| Layer | Technology |
|-------|------------|
| Framework | ASP.NET Core MVC, .NET 9 (EF Core 9, Identity 9) |
| ORM | Entity Framework Core (Code-First + Migrations) |
| Database | SQL Server |
| Identity | ASP.NET Core Identity with roles (`Admin`, `Customer`) |
| UI | Razor Views, Bootstrap 5, Bootstrap Icons, custom CSS theme |
| Patterns | Layered architecture, Repository + Service layer, ViewModels, Areas, View Components |

---

## Quick start

```bash
# 1. Configure the connection string in BuildMart/appsettings.json

# 2. Create the database
cd BuildMart
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update

# 3. Run
dotnet run
```

The application seeds roles, users, catalogue data and sample orders on first run.

### Seeded accounts

| Role | Email | Password |
|------|-------|----------|
| Admin | `admin@buildmart.com` | `Admin@123456` |
| Customer | `customer@buildmart.com` | `Customer@123456` |

---

## Documentation

| Document | Contents |
|----------|----------|
| `docs/01-SETUP-GUIDE.md` | Prerequisites, configuration, migrations, seeding, routes, troubleshooting |
| `docs/02-TRACEABILITY-MATRIX.md` | Every requirement mapped to the files that implement it |
| `docs/03-TECHNICAL-DEFENSE-GUIDE.md` | Prepared technical questions and answers with file references |
| `docs/04-COMPLIANCE-AUDIT-CHECKLIST.md` | Final compliance checklist plus a manual smoke test script |

---

## Project layout

```
BuildMart/
├── Models/          Domain entities and enums
├── Data/            DbContext, seeder, role constants
├── Repositories/    Generic + product/order repositories
├── Services/        Catalog, cart, orders, inventory, reviews, reports, file storage
├── ViewModels/      Form and projection view models
├── ViewComponents/  Cart badge, wishlist badge, category menu
├── Controllers/     Storefront controllers
├── Views/           Storefront views, layout and shared partials
├── Areas/Admin/     Admin controllers, models, views and layout
└── wwwroot/         css/site.css, js/site.js, uploads/
docs/                Setup, traceability, defense and compliance documents
```

---

## Data integrity notes

- **No overselling.** Stock is validated in the cart, re-validated at checkout and
  decremented inside a single database transaction.
- **Cancellation restores stock**, and cancelled orders are excluded from all sales figures.
- **Order history is immutable.** `OrderItem` snapshots the product name and unit price;
  products referenced by orders are deactivated rather than deleted.
- **No orphan files.** Replacing or deleting an image removes the previous file from disk.
- **No hard-coded numbers.** Every dashboard and report value is computed with LINQ
  aggregates against the live database.
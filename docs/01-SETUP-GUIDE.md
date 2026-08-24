# BuildMart — Setup & Operations Guide

BuildMart is a production-quality **ASP.NET Core MVC (.NET 8)** e-commerce and
inventory management system for a building-materials supplier. This guide explains how
to configure, migrate, seed, run and operate the system.

---

## 1. Prerequisites

| Requirement | Version / Notes |
|-------------|-----------------|
| .NET SDK | 8.0 or later (`dotnet --version`) |
| SQL Server | SQL Server 2019+, SQL Server Express, or LocalDB |
| EF Core tools | `dotnet tool install --global dotnet-ef` |
| IDE (optional) | Visual Studio 2022, JetBrains Rider, or VS Code |

---

## 2. Configuration

Open `BuildMart/appsettings.json` and adjust the connection string plus the seed
credentials.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=BuildMartDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "SeedSettings": {
    "AdminEmail": "admin@buildmart.com",
    "AdminPassword": "Admin@123456",
    "CustomerEmail": "customer@buildmart.com",
    "CustomerPassword": "Customer@123456"
  }
}
```

Alternative connection strings:

| Environment | Connection string |
|-------------|-------------------|
| LocalDB | `Server=(localdb)\MSSQLLocalDB;Database=BuildMartDb;Trusted_Connection=True;TrustServerCertificate=True` |
| SQL Express | `Server=.\SQLEXPRESS;Database=BuildMartDb;Trusted_Connection=True;TrustServerCertificate=True` |
| SQL Auth | `Server=localhost,1433;Database=BuildMartDb;User Id=sa;Password=YourPassword;TrustServerCertificate=True` |

---

## 3. Database migrations

### .NET CLI

```bash
cd BuildMart
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Package Manager Console (Visual Studio)

```powershell
Add-Migration InitialCreate
Update-Database
```

`Program.cs` also calls `DbSeeder.SeedAsync(...)` at startup, which invokes
`Database.MigrateAsync()`. Pending migrations are therefore applied automatically the
first time the application runs.

---

## 4. Running the application

```bash
cd BuildMart
dotnet run
```

Then open the URL printed in the console (typically `https://localhost:7150` or
`http://localhost:5150`).

---

## 5. Seeded accounts

| Role | Email | Password | Lands on |
|------|-------|----------|----------|
| Admin | `admin@buildmart.com` | `Admin@123456` | `/Admin/Dashboard` |
| Customer | `customer@buildmart.com` | `Customer@123456` | Storefront home |

Seeding is **idempotent**: each block only inserts rows when the corresponding table
is empty, so restarting the application never duplicates data.

The seeder creates:

- Roles: `Admin`, `Customer`
- One administrator account and one demo customer account
- Categories (Cement, Steel & Rebar, Bricks & Blocks, Timber, Paints & Coatings,
  Plumbing, Electrical, Tools & Hardware, Insulation, Tiles & Flooring)
- Brands (manufacturers/suppliers)
- Tags used for the many-to-many product classification
- Products with prices, discounts, SKUs, stock quantities and units
- Product gallery images
- Sample orders with order items, reviews and wishlist entries

---

## 6. Image uploads

| Purpose | Folder | Field |
|---------|--------|-------|
| Product main image and gallery | `wwwroot/uploads/products` | `ImageFile`, `GalleryFiles` |
| Category image | `wwwroot/uploads/categories` | `ImageFile` |
| Brand logo | `wwwroot/uploads/brands` | `LogoFile` |

Rules enforced by `Services/FileStorageService.cs`:

- Allowed extensions: `.jpg`, `.jpeg`, `.png`, `.webp`, `.gif`
- Content type must start with `image/`
- Maximum size: 5 MB
- File names are replaced with a GUID to avoid collisions and path traversal
- Replacing an image deletes the previous physical file
- Deleting an entity deletes its physical image files (no orphan files)
- Target folders are created automatically when missing

---

## 7. Project structure

```
BuildMart/
├── Models/          Domain entities + enums
├── Data/            ApplicationDbContext, DbSeeder, RoleConstants
├── Repositories/    Generic repository + product/order repositories
├── Services/        Business logic (catalog, cart, orders, inventory, reports, files)
├── ViewModels/      Form + projection view models
├── ViewComponents/  Cart badge, wishlist badge, category menu
├── Controllers/     Storefront controllers
├── Views/           Storefront Razor views + shared layout/partials
├── Areas/Admin/     Admin area: controllers, models, views, layout
└── wwwroot/         css/site.css, js/site.js, uploads/
```

---

## 8. Route map

### Storefront

| Route | Purpose |
|-------|---------|
| `/` | Home page (hero, categories, featured, best sellers, brands, reviews) |
| `/Products` | Catalogue with search, filters, sorting and pagination |
| `/Products/Details/{id}` | Product details, gallery, reviews, related products |
| `/Categories`, `/Categories/Details/{id}` | Category browsing |
| `/Brands`, `/Brands/Details/{id}` | Brand browsing |
| `/Account/Register`, `/Account/Login` | Identity registration and sign-in |
| `/Account/Profile`, `/Account/ChangePassword` | Profile management |
| `/Cart`, `/Cart/Checkout` | Shopping cart and checkout |
| `/Orders`, `/Orders/Details/{id}`, `/Orders/Track/{id}` | Order history and tracking |
| `/Wishlist` | Saved products |
| `/Reviews` | Reviews written by the signed-in customer |

### Admin area (requires the `Admin` role)

| Route | Purpose |
|-------|---------|
| `/Admin/Dashboard` | KPI cards, 14-day sales trend, status breakdown, stock alerts |
| `/Admin/Dashboard/Settings` | Store configuration and system information |
| `/Admin/Products` | Product list, create, edit, details, delete, gallery CRUD |
| `/Admin/Categories` | Category CRUD |
| `/Admin/Brands` | Brand CRUD |
| `/Admin/Inventory` | Stock list, quick update, detailed stock update |
| `/Admin/Orders` | Order list, details, status and payment status updates |
| `/Admin/Customers` | User list, details, activate/deactivate |
| `/Admin/Reviews` | Review moderation (approve, unpublish, delete) |
| `/Admin/Reports` | Sales, product, customer and order reports |

---

## 9. Troubleshooting

| Symptom | Resolution |
|---------|------------|
| `A network-related or instance-specific error` | Verify SQL Server is running and the connection string server name is correct |
| `Login failed for user` | Use `Trusted_Connection=True` or correct SQL credentials |
| `No migrations found` | Run `dotnet ef migrations add InitialCreate` before `database update` |
| Images do not display | Confirm the file exists under `wwwroot/uploads/...`; the app auto-creates folders on first upload |
| Cannot reach `/Admin` | Sign in with the seeded admin account; the area requires the `Admin` role |
| Want a clean database | Drop `BuildMartDb`, then run the app again to re-migrate and re-seed |
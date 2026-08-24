# BuildMart Building Materials Store — Project Documentation

> ASP.NET Core MVC • C# • Entity Framework Core • SQL Server • ASP.NET Core Identity
> Language: **English only** • Layout: **Left-to-Right (`lang="en"`, `dir="ltr"`)**

---

## 1. General Overview

### 1.1 Project Purpose

**BuildMart** is a production-quality ASP.NET Core MVC web application that operates a
building-materials retail business online. It combines two tightly integrated subsystems:

1. **A customer-facing e-commerce storefront** — browse, search, filter, compare, wishlist,
   cart, checkout, order tracking, and product reviews.
2. **An administrative back office** — catalog management, image management, inventory
   control, order fulfilment, customer management, review moderation, and
   database-driven reporting.

Every screen is backed by a real SQL Server database accessed through Entity Framework Core.
There are no static mock pages and no simulated data flows: adding a product to a cart writes
a `CartItem` row, checkout writes `Order` + `OrderItem` rows and decrements
`Product.StockQuantity`, and every dashboard figure is produced by a LINQ aggregate executed
against the database.

### 1.2 Business Domain

The building-materials trade has characteristics that a generic online shop does not handle:

| Domain characteristic | How BuildMart models it |
|---|---|
| Products are sold in **physical units**, not just "pieces" | `Product.Unit` (Piece, Bag, Box, Meter, Square Meter, Ton, Kilogram, Liter) |
| Items are **heavy**, so shipping depends on weight | `Product.Weight` (kg per unit) |
| Trade customers buy by **brand/manufacturer** | `Brand` entity, brand filter, "Trusted Brands" homepage section |
| Stock is finite and site delays are costly | Inventory module with Low-Stock / Out-of-Stock views, stock validated at add-to-cart **and** at checkout |
| Materials are grouped by **work stage** | `Category` (Cement, Steel, Bricks, Blocks, Sand, Gravel, Tiles, Paint, Plumbing, Electrical Materials, Tools, Insulation) |
| Buyers search by technical attribute | `Tag` M:N (Heavy Duty, Waterproof, Premium, Outdoor, Indoor, Construction, Professional) |
| Site payments are often offline | `PaymentMethod`: Cash on Delivery, Bank Transfer |
| Internal codes drive warehouse picking | `Product.SKU`, unique and searchable |

### 1.3 Objectives — the problem being solved

**Problem.** A traditional building-materials merchant keeps its catalog on paper or in a
spreadsheet. Consequences: customers cannot see prices or availability without phoning the
branch; the stock figure the salesperson quotes is stale, so orders are accepted for material
that is not on the yard; orders are handwritten and lost; and the owner has no reliable answer
to "what sold last month?" or "what is about to run out?".

**Objectives.**

| # | Objective | Delivered by |
|---|---|---|
| O1 | Publish the full catalog with live prices, discounts and availability | `Product`, `ProductsController.Index/Details` |
| O2 | Let a customer find a product in under three interactions | Keyword search + Category/Brand/Price/Unit/Stock filters |
| O3 | Never accept an order that exceeds physical stock | `CartService` + `OrderService` stock guards |
| O4 | Give every order an auditable lifecycle | `Order.Status`: Pending → Confirmed → Processing → Shipped → Delivered / Cancelled |
| O5 | Warn the owner before stock runs out | Inventory module: `StockQuantity <= LowStockThreshold` |
| O6 | Replace guesswork with measured facts | Sales / Product / Customer / Order reports computed with LINQ aggregates |
| O7 | Separate customer and staff capabilities securely | ASP.NET Core Identity + `[Authorize(Roles = "Admin")]` on the whole Admin area |
| O8 | Build trust in the brand | Moderated customer reviews with 1–5 star ratings |

### 1.4 Main Features

**Customer**

- Browse the catalog with paging, sorting (newest, price ascending/descending, rating).
- Keyword search across product **name, SKU, description and brand name**.
- Filter by category, brand, price range, unit, stock status and featured flag.
- Product details: image gallery, discounted price, unit, weight, SKU, stock badge, tags, approved reviews.
- Shopping cart: add, update quantity, remove, clear, live subtotal / total / item count badge.
- Checkout: name, phone, shipping address, payment method, order summary, confirmation page.
- My Orders + Order Details with a visual status tracker.
- Wishlist: add, remove, move to cart, duplicates blocked by a unique index.
- Reviews: rate 1–5, comment, view own reviews (with moderation state).
- Profile: edit full name / phone / address, change password.

**Administrator**

- Dashboard with seven live KPI cards.
- Full CRUD for Products, Categories, Brands.
- Product image gallery CRUD: multi-upload, set primary, delete (file removed from disk).
- Inventory: current stock, adjust stock inline, low-stock and out-of-stock views.
- Orders: list, filter by status, view details, advance status, cancel (stock restored).
- Customers: list, order count, lifetime spend, detail view.
- Reviews: approve, reject, delete.
- Reports: Sales, Product, Customer, Order — all database-driven, with Chart.js charts.
- Settings: store profile and low-stock threshold.

---

## 2. System Architecture

### 2.1 Architectural style

BuildMart uses **layered MVC with a Repository + Service layer**. Controllers are thin: they
bind input, call a service, and select a view. All business rules live in services.

```
┌──────────────────────────────────────────────────────────────────────┐
│ PRESENTATION            Razor Views (.cshtml), Tag Helpers,          │
│                         Partial Views, View Components, Bootstrap 5  │
├──────────────────────────────────────────────────────────────────────┤
│ CONTROLLER              /Controllers (customer)                      │
│                         /Areas/Admin/Controllers (staff)             │
│                         ViewModels + ViewBag/ViewData for metadata    │
├──────────────────────────────────────────────────────────────────────┤
│ SERVICE (business rules)  IProductService  ICartService               │
│                           IOrderService    IReviewService            │
│                           IWishlistService IReportService            │
│                           IFileService (image upload/delete)         │
├──────────────────────────────────────────────────────────────────────┤
│ REPOSITORY (data access)  IRepository<T> / Repository<T>             │
│                           IProductRepository (LINQ, Include)         │
├──────────────────────────────────────────────────────────────────────┤
│ DATA                    ApplicationDbContext (Fluent API)            │
│                         DbSeeder, EF Core Migrations                 │
├──────────────────────────────────────────────────────────────────────┤
│ DATABASE                SQL Server (BuildMartDb)                     │
└──────────────────────────────────────────────────────────────────────┘
```

Everything is wired with **Dependency Injection** in `Program.cs`; no controller ever
instantiates a service or a `DbContext` with `new`.

### 2.2 Request lifecycle example — "Add to Cart"

1. `POST /Cart/Add` with `productId`, `quantity`, antiforgery token.
2. `CartController.Add` → `[Authorize]` confirms the caller is signed in.
3. `ICartService.AddToCartAsync(userId, productId, quantity)`.
4. Service loads the product, rejects the request if `quantity > StockQuantity`
   or if the product is inactive.
5. Service resolves the caller's `Cart` (1:1 with `ApplicationUser`; created on first use),
   then inserts or increments the matching `CartItem`, storing the effective unit price.
6. `SaveChangesAsync()`, `TempData["Success"]` set, redirect to the cart.
7. The `CartSummaryViewComponent` in the navbar re-queries the item count on the next render.

### 2.3 Project structure

```
BuildMart/
├── Program.cs                          Composition root: DbContext, Identity, DI, routing, seeding
├── appsettings.json                    ConnectionStrings:DefaultConnection, StoreSettings
├── BuildMart.csproj
│
├── Models/                             13 EF Core entities + enums
│   ├── ApplicationUser.cs   Category.cs   Brand.cs        Product.cs
│   ├── ProductImage.cs      Tag.cs        ProductTag.cs   Cart.cs
│   ├── CartItem.cs          Order.cs      OrderItem.cs    Review.cs
│   ├── Wishlist.cs
│   └── Enums/ProductUnit.cs OrderStatus.cs PaymentMethod.cs PaymentStatus.cs
│
├── Data/
│   ├── ApplicationDbContext.cs         All Fluent API relationship configuration
│   └── DbSeeder.cs                     Roles, users, 12 categories, 6 brands, 24 products,
│                                       tags, product-tags, images, orders, reviews, wishlists
│
├── Repositories/
│   ├── IRepository.cs / Repository.cs          Generic async CRUD
│   └── IProductRepository.cs / ProductRepository.cs   Search, filter, eager loading
│
├── Services/
│   ├── IProductService.cs  / ProductService.cs
│   ├── ICartService.cs     / CartService.cs
│   ├── IOrderService.cs    / OrderService.cs
│   ├── IReviewService.cs   / ReviewService.cs
│   ├── IWishlistService.cs / WishlistService.cs
│   ├── IReportService.cs   / ReportService.cs
│   └── IFileService.cs     / FileService.cs
│
├── ViewModels/                         Column-level projections (DTOs)
│   ├── ProductListViewModel.cs  ProductDetailsViewModel.cs  ProductFormViewModel.cs
│   ├── ProductFilterViewModel.cs PagedResult.cs
│   ├── CartViewModel.cs         CheckoutViewModel.cs        OrderListViewModel.cs
│   ├── OrderDetailsViewModel.cs DashboardViewModel.cs
│   ├── SalesReportViewModel.cs  ProductReportViewModel.cs
│   ├── CustomerReportViewModel.cs OrderReportViewModel.cs
│   └── Account/ (RegisterViewModel, LoginViewModel, ProfileViewModel, ChangePasswordViewModel)
│
├── Controllers/                        Customer side
│   ├── HomeController.cs      ProductsController.cs   CategoriesController.cs
│   ├── BrandsController.cs    CartController.cs       OrdersController.cs
│   ├── WishlistController.cs  ReviewsController.cs    AccountController.cs
│
├── Areas/Admin/
│   ├── Controllers/           DashboardController.cs  ProductsController.cs
│   │                          CategoriesController.cs BrandsController.cs
│   │                          ProductImagesController.cs InventoryController.cs
│   │                          OrdersController.cs     CustomersController.cs
│   │                          ReviewsController.cs    ReportsController.cs
│   │                          SettingsController.cs
│   └── Views/                 One folder per controller + Views/Shared/_AdminLayout.cshtml
│
├── ViewComponents/
│   ├── CartSummaryViewComponent.cs     Live cart badge in the navbar
│   ├── CategoryMenuViewComponent.cs    Active categories in the mega-menu
│   └── FeaturedProductsViewComponent.cs
│
├── Views/
│   ├── Shared/_Layout.cshtml _Navbar.cshtml _Footer.cshtml
│   │          _ProductCard.cshtml _CategoryCard.cshtml _BrandCard.cshtml
│   │          _CartSummary.cshtml _DashboardCard.cshtml _Pager.cshtml
│   │          _StarRating.cshtml _ValidationScriptsPartial.cshtml
│   ├── Home/ Products/ Categories/ Brands/ Cart/ Orders/ Wishlist/ Reviews/ Account/
│   └── _ViewImports.cshtml  _ViewStart.cshtml
│
├── wwwroot/
│   ├── css/buildmart.css               Design tokens, cards, badges, dashboard
│   ├── js/buildmart.js                 Filter submit, quantity stepper, image preview
│   ├── images/                         Static brand/marketing art
│   └── uploads/
│       ├── products/                   Product images (unique GUID filenames)
│       ├── categories/
│       └── brands/
│
└── docs/                               This documentation set
```

**Business logic is never placed in a controller.** Stock validation lives in `CartService` and
`OrderService`; image path handling lives in `FileService`; report aggregation lives in
`ReportService`.

---

## 3. Database Design

Database name: **BuildMartDb**. Provider: SQL Server. All tables are created by EF Core
migrations; Identity contributes `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, and the
remaining Identity tables.

### 3.1 Entity summary (13 models)

| # | Model | Table | Primary Key | Foreign Keys |
|---|---|---|---|---|
| 1 | `ApplicationUser` | `AspNetUsers` | `Id` (string) | — |
| 2 | `Category` | `Categories` | `Id` (int) | — |
| 3 | `Brand` | `Brands` | `Id` (int) | — |
| 4 | `Product` | `Products` | `Id` (int) | `CategoryId`, `BrandId` |
| 5 | `ProductImage` | `ProductImages` | `Id` (int) | `ProductId` |
| 6 | `Tag` | `Tags` | `Id` (int) | — |
| 7 | `ProductTag` | `ProductTags` | composite (`ProductId`, `TagId`) | `ProductId`, `TagId` |
| 8 | `Cart` | `Carts` | `Id` (int) | `ApplicationUserId` (unique) |
| 9 | `CartItem` | `CartItems` | `Id` (int) | `CartId`, `ProductId` |
| 10 | `Order` | `Orders` | `Id` (int) | `ApplicationUserId` |
| 11 | `OrderItem` | `OrderItems` | `Id` (int) | `OrderId`, `ProductId` |
| 12 | `Review` | `Reviews` | `Id` (int) | `ProductId`, `ApplicationUserId` |
| 13 | `Wishlist` | `Wishlists` | `Id` (int) | `ApplicationUserId`, `ProductId` |

### 3.2 Field-level design

**ApplicationUser** (`: IdentityUser`)
`Id`, `UserName`, `Email`, `PasswordHash`, `PhoneNumber` (inherited) + `FullName` (required, 100),
`Address` (required, 250), `CreatedAt` (UTC).
Navigation: `Cart` (1:1), `Orders`, `Reviews`, `WishlistItems`.

**Category** — `Id`, `Name` (required, 100, unique), `Description` (500),
`ImageUrl` (255), `IsActive` (bool, default `true`), `CreatedAt`. Navigation: `Products`.

**Brand** — `Id`, `Name` (required, 100, unique), `Description` (500), `LogoUrl` (255),
`IsActive`. Navigation: `Products`.

**Product** — `Id`, `Name` (required, 150), `Description` (required, 2000),
`Price` (`decimal(18,2)`, `Range(0.01, 1_000_000)`), `DiscountPrice` (nullable
`decimal(18,2)`), `StockQuantity` (`Range(0, int.Max)`), `Unit` (`ProductUnit` enum),
`SKU` (required, 50, **unique index**), `Weight` (`decimal(18,3)`, kg),
`ImageUrl` (255, primary/cover image), `IsFeatured`, `IsActive`,
`CategoryId` (FK), `BrandId` (FK), `CreatedAt`, `UpdatedAt`.
Computed (not mapped): `EffectivePrice`, `HasDiscount`, `DiscountPercentage`, `StockStatus`.

**ProductImage** — `Id`, `ImageUrl` (required, 255), `ProductId` (FK), `IsPrimary`, `CreatedAt`.

**Tag** — `Id`, `Name` (required, 50, unique). Navigation: `ProductTags`.

**ProductTag** (join entity) — composite key (`ProductId`, `TagId`), both FKs, `Cascade` delete.

**Cart** — `Id`, `ApplicationUserId` (FK, **unique index** ⇒ enforces 1:1), `CreatedAt`.

**CartItem** — `Id`, `CartId` (FK), `ProductId` (FK), `Quantity` (`Range(1, 10000)`),
`UnitPrice` (`decimal(18,2)`, snapshot of the effective price). Unique index (`CartId`, `ProductId`).

**Order** — `Id`, `OrderNumber` (`BM-{yyyyMMdd}-{Id:D5}`), `ApplicationUserId` (FK),
`OrderDate`, `TotalAmount` (`decimal(18,2)`), `Status` (`OrderStatus`),
`ShippingAddress` (required, 250), `PhoneNumber` (required, `[Phone]`),
`PaymentMethod` (`PaymentMethod`), `PaymentStatus` (`PaymentStatus`), `CustomerName`, `Notes`.

**OrderItem** — `Id`, `OrderId` (FK, `Cascade`), `ProductId` (FK, `Restrict` so history
survives), `Quantity`, `UnitPrice`, `TotalPrice` (persisted line total for historic accuracy).

**Review** — `Id`, `ProductId` (FK), `ApplicationUserId` (FK), `Rating` (`Range(1,5)`),
`Comment` (required, 1000), `CreatedAt`, `IsApproved` (default `false`).
Unique index (`ProductId`, `ApplicationUserId`) ⇒ one review per product per customer.

**Wishlist** — `Id`, `ApplicationUserId` (FK), `ProductId` (FK), `CreatedAt`.
Unique index (`ApplicationUserId`, `ProductId`) ⇒ duplicates impossible at database level.

### 3.3 Relationships

**One-to-One (1:1)**

| Parent | Child | Enforcement |
|---|---|---|
| `ApplicationUser` | `Cart` | `HasOne(u => u.Cart).WithOne(c => c.User).HasForeignKey<Cart>(c => c.ApplicationUserId)` + unique index on `Carts.ApplicationUserId` |

**One-to-Many (1:N)**

| Parent | Child | Delete behaviour |
|---|---|---|
| `Category` | `Product` | `Restrict` (cannot delete a category still holding products) |
| `Brand` | `Product` | `Restrict` |
| `Product` | `ProductImage` | `Cascade` |
| `Product` | `CartItem` | `Cascade` |
| `Product` | `Review` | `Cascade` |
| `Product` | `Wishlist` | `Cascade` |
| `Product` | `OrderItem` | `Restrict` (protects order history) |
| `ApplicationUser` | `Order` | `Restrict` |
| `ApplicationUser` | `Review` | `Cascade` |
| `ApplicationUser` | `Wishlist` | `Cascade` |
| `Cart` | `CartItem` | `Cascade` |
| `Order` | `OrderItem` | `Cascade` |

**Many-to-Many (M:N)**

`Product` ↔ `Tag` through the explicit join entity **`ProductTag`**, composite primary key
(`ProductId`, `TagId`), configured with Fluent API. The join entity is explicit (not a skip
navigation shadow table) so it appears in the class diagram and can be queried directly.

### 3.4 Referential-integrity rationale

- `Restrict` on `OrderItem → Product` and `Order → ApplicationUser` means historical invoices
  can never be silently destroyed by deleting a product or a customer.
- `Restrict` on `Product → Category/Brand` forces the administrator to re-assign products
  before removing a taxonomy row; the UI surfaces this as a friendly validation message
  instead of a database exception.
- `Cascade` is used only where the child has no meaning without its parent
  (images, cart lines, order lines, reviews, wishlist rows, product-tag links).

---

## 4. User Guide (Customer)

### 4.1 Registration
1. Open the site and click **Register** in the top-right of the navbar.
2. Complete Full Name, Email, Phone Number, Address, Password, Confirm Password.
3. Validation is immediate (jQuery Unobtrusive) and repeated on the server:
   password ≥ 6 chars with upper, lower and digit; e-mail must be unique and well formed;
   phone must be a valid phone number.
4. On success you are assigned the **Customer** role, signed in automatically, and an empty
   `Cart` is created on your first cart action.

### 4.2 Login / Logout
- **Login** — enter e-mail and password; tick *Remember me* for a persistent cookie.
  Five failed attempts lock the account for five minutes.
- **Logout** — the **Logout** button in the account dropdown posts to `Account/Logout`
  (POST + antiforgery token) and clears the authentication cookie.
- **Forgot Password** — request a reset token from `Account/ForgotPassword`; in the
  development configuration the generated reset link is written to the application log.

### 4.3 Browsing products
- **Products** in the navbar lists all active products, 12 per page, with a cover image,
  name, category, brand, unit, price (original struck through when discounted) and a stock
  badge (*In Stock* / *Low Stock* / *Out of Stock*).
- **Categories** shows every active category as a card; clicking one opens the product list
  pre-filtered to that category.
- **Brands** works the same way for manufacturers.

### 4.4 Searching
Type into the navbar search box and press **Search**. The keyword is matched against
product **name**, **SKU**, **description** and **brand name** in a single LINQ query. Results
open on the Products page with the keyword retained in the filter panel and the match count
shown via `ViewBag.ResultCount`.

### 4.5 Filtering
The left-hand filter panel on the Products page combines:
Category • Brand • Min Price • Max Price • Unit • In-Stock only • Featured only • Sort order.
Filters compose (they are `AND`ed), survive paging through `asp-route-*` values, and can be
cleared with **Reset Filters**.

### 4.6 Product details
The details page shows the image gallery (primary image first, thumbnails switch the main
image), full description, SKU, unit, weight, stock status, tags, average rating, the review
list, a quantity stepper with **Add to Cart**, an **Add to Wishlist** button, and related
products from the same category.

### 4.7 Adding products to the cart
1. Choose a quantity (the stepper cannot exceed available stock).
2. Click **Add to Cart**. You must be signed in; otherwise you are redirected to Login and
   returned to the product afterwards.
3. The navbar cart badge updates. If the requested quantity exceeds stock, the operation is
   refused with the exact quantity still available.

### 4.8 Shopping cart
`Cart/Index` lists each line with thumbnail, name, unit price, quantity input, line total and
a remove button, plus **Update Cart**, **Clear Cart**, subtotal, shipping and total.
Every quantity change is re-validated against current stock.

### 4.9 Checkout and creating an order
1. Click **Proceed to Checkout**.
2. Full Name, Phone Number and Shipping Address are pre-filled from your profile; edit if needed.
3. Choose **Cash on Delivery** or **Bank Transfer**.
4. Review the order summary (products, quantities, unit prices, subtotal, total).
5. **Place Order** runs inside a database transaction: stock is re-checked, the `Order` and its
   `OrderItem` rows are inserted, `Product.StockQuantity` is decremented, and the cart is emptied.
6. You land on **Order Confirmation** showing your order number, e.g. `BM-20260315-00042`.

### 4.10 Tracking orders
**My Account → My Orders** lists order number, date, item count, total, payment status and
current status. **View Details** opens the full invoice with a progress tracker
(Pending → Confirmed → Processing → Shipped → Delivered). Orders still *Pending* or
*Confirmed* can be cancelled, which restores the reserved stock.

### 4.11 Wishlist
Click the heart on any product card or the **Add to Wishlist** button. `Wishlist/Index` lets you
open the product, **Move to Cart**, or remove the entry. A duplicate add is rejected by the
unique index and reported as "This product is already in your wishlist".

### 4.12 Reviews
On a product you have not yet reviewed, choose 1–5 stars, write a comment and submit. The
review is stored with `IsApproved = false` and becomes publicly visible only after an
administrator approves it. **My Account → My Reviews** shows your reviews with their
moderation state.

### 4.13 Profile
**My Account → Profile** edits Full Name, Phone Number and Address.
**Change Password** requires the current password and is handled entirely by
`UserManager.ChangePasswordAsync`.

---

## 5. Admin Guide

Sign in with an account in the **Admin** role and open **/Admin/Dashboard**. The whole area is
protected by `[Authorize(Roles = "Admin")]`; a signed-in Customer who types an admin URL
receives **HTTP 403 Access Denied**, and an anonymous visitor is redirected to Login.

### 5.1 Dashboard
Seven live KPI cards rendered through the reusable `_DashboardCard` partial:
Total Products • Total Customers • Total Orders • Total Sales • Pending Orders •
Low Stock Products • Out of Stock Products. Below them: the latest five orders, the top five
best-selling products, and a 30-day sales line chart. Every number comes from a LINQ
aggregate in `ReportService.GetDashboardAsync()`.

### 5.2 Product management
- **List** — searchable, filterable table with a 60 px thumbnail, SKU, category, brand, price,
  stock, featured/active badges.
- **Create / Edit** — one form covering Name, Description, Price, Discount Price, Stock
  Quantity, Unit, SKU, Weight, Category, Brand, cover Image upload, Featured and Active flags.
  Server-side rules: SKU unique, `DiscountPrice < Price`.
- **Details** — everything plus the image gallery, tags and reviews.
- **Delete** — confirmation page; blocked with an explanatory message if the product already
  appears in an order (`Restrict`), so history is preserved. Deleting an eligible product also
  removes its image files from disk.

### 5.3 Image management
`/Admin/ProductImages/Manage/{productId}` provides the complete image CRUD:
multi-file **Upload**, thumbnail **Display**, **Set as Primary** (which also updates
`Product.ImageUrl`), and **Delete** (removes the row *and* the physical file).
`FileService` validates extension (`.jpg .jpeg .png .webp .gif`), MIME type and a 5 MB size
limit, and stores each file as `{Guid}{ext}` under `wwwroot/uploads/products`.

### 5.4 Category management
Full CRUD with image upload, active toggle and a product count per category. A category that
still owns products cannot be deleted.

### 5.5 Brand management
Full CRUD with logo upload, active toggle and a product count per brand.

### 5.6 Inventory
A single operational screen: current stock, unit, stock status badge, and an inline
**Adjust Stock** form (set an absolute value or apply a delta). Tabs filter to
**Low Stock** (`0 < StockQuantity <= threshold`) and **Out of Stock** (`StockQuantity == 0`).
The threshold is configurable in Settings.

### 5.7 Order management
List with status tabs and totals. Details shows the customer, contact data, shipping address,
payment method/status and every line item. **Update Status** advances the order through the
lifecycle; setting **Cancelled** restores stock; setting **Delivered** marks a Cash-on-Delivery
order as Paid.

### 5.8 Customer management
List of every user in the **Customer** role with registration date, order count and lifetime
spend. Details shows the profile, order history, reviews and wishlist.

### 5.9 Review moderation
Pending / Approved / All tabs. Actions: **Approve** (publishes the review),
**Reject** (returns it to unapproved), **Delete** (removes it permanently).

### 5.10 Reports
| Report | Contents |
|---|---|
| **Sales** | Total sales, order count, average order value, sales by date (chart), sales by product (table), optional date range |
| **Product** | Best sellers by quantity and by revenue, low stock, out of stock, products per category |
| **Customer** | Total customers, most active by order count, highest spending by total value |
| **Order** | Count and value per status: Pending, Confirmed, Processing, Shipped, Delivered, Cancelled + doughnut chart |

All values are produced by `ReportService` LINQ queries against SQL Server — nothing is hard-coded.

### 5.11 Settings
Store name, contact e-mail, phone, address, shipping fee and the low-stock threshold used by
the Inventory module and the dashboard.

---

## 6. Setup and Migrations

1. **Connection string** — `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=BuildMartDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   }
   ```
2. **Create the database** — Package Manager Console:
   ```powershell
   Add-Migration InitialCreate
   Update-Database
   ```
   or .NET CLI:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```
3. **Run** — `dotnet run` (or F5). `Program.cs` calls `DbSeeder.SeedAsync` on startup, which
   creates the roles, the default users and all sample data if the tables are empty.
4. **Default accounts**

   | Role | Email | Password |
   |---|---|---|
   | Admin | `admin@buildmart.com` | `Admin@123` |
   | Customer | `customer@buildmart.com` | `Customer@123` |

   Additional sample customers: `sara.hughes@example.com`, `omar.khalid@example.com`,
   `daniel.reed@example.com` — all with `Customer@123`.

---

## 7. Documentation Index

| File | Contents |
|---|---|
| `01-Project-Documentation.md` | This file — overview, objectives, architecture, database design, user guide, admin guide, setup |
| `02-Class-Diagram.md` | Complete class diagram, ER diagram, relationship matrix |
| `03-Implementation-Blueprint.md` | Compile-ready C# for models, `ApplicationDbContext`, seeder, services, controllers, views |
| `04-Requirement-Traceability.md` | Requirement → file/class → implementation → how to demonstrate |
| `05-Technical-Defense-Guide.md` | 36 defense topics with answers tied to the real code |
| `06-Compliance-Audit-Checklist.md` | Implemented / Verified / Demonstrable audit table |
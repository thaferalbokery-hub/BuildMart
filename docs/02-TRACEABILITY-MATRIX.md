# BuildMart — Requirement to Code Traceability Matrix

Every functional requirement is mapped to the exact source files that implement it, so
each item can be verified directly in the codebase.

---

## A. Project setup and architecture

| ID | Requirement | Implementation |
|----|-------------|----------------|
| A1 | ASP.NET Core MVC project (.NET 9) | `BuildMart/BuildMart.csproj` |
| A2 | Dependency injection, middleware pipeline, routing | `BuildMart/Program.cs` |
| A3 | Configuration + connection string + seed settings | `BuildMart/appsettings.json`, `appsettings.Development.json` |
| A4 | Layered architecture (Views → Controllers → Services → Repositories → EF Core) | `Controllers/`, `Services/`, `Repositories/`, `Data/` |
| A5 | Areas used to isolate administration | `Areas/Admin/**`, area route in `Program.cs` |
| A6 | English UI, left-to-right layout | `Views/Shared/_Layout.cshtml` (`lang="en"`, `dir="ltr"`) |

## B. Domain model and relationships

| ID | Requirement | Implementation |
|----|-------------|----------------|
| B1 | `Product` entity with price, discount, SKU, unit, weight, stock, flags | `Models/Product.cs` |
| B2 | `Category` entity | `Models/Category.cs` |
| B3 | `Brand` entity | `Models/Brand.cs` |
| B4 | `ProductImage` gallery entity | `Models/ProductImage.cs` |
| B5 | `Tag` + `ProductTag` join entity (many-to-many) | `Models/Tag.cs`, `Models/ProductTag.cs` |
| B6 | `Cart` + `CartItem` | `Models/Cart.cs`, `Models/CartItem.cs` |
| B7 | `Order` + `OrderItem` with historical price snapshot | `Models/Order.cs`, `Models/OrderItem.cs` |
| B8 | `Review` with rating and approval flag | `Models/Review.cs` |
| B9 | `Wishlist` | `Models/Wishlist.cs` |
| B10 | Custom Identity user (`FullName`, `Address`, `IsActive`, `CreatedAt`) | `Models/ApplicationUser.cs` |
| B11 | Enumerations (`ProductUnit`, `OrderStatus`, `PaymentMethod`, `PaymentStatus`, `StockStatus`) | `Models/Enums.cs` |
| B12 | One-to-one relationship (User → Cart) | `Data/ApplicationDbContext.cs` (`HasOne(...).WithOne(...)`) |
| B13 | One-to-many relationships (Category→Products, Brand→Products, Order→OrderItems, …) | `Data/ApplicationDbContext.cs` |
| B14 | Many-to-many relationship with an explicit join entity | `Data/ApplicationDbContext.cs` (`ProductTag` composite key) |
| B15 | Delete behaviours protecting order history | `Data/ApplicationDbContext.cs` (`OnDelete(DeleteBehavior.Restrict)`) |
| B16 | Data annotations for validation on all forms | `ViewModels/*.cs`, `Models/*.cs` |

## C. Database, migrations and seeding

| ID | Requirement | Implementation |
|----|-------------|----------------|
| C1 | EF Core Code-First `DbContext` with all `DbSet`s | `Data/ApplicationDbContext.cs` |
| C2 | Fluent API configuration in `OnModelCreating` | `Data/ApplicationDbContext.cs` |
| C3 | Migration workflow (`Add-Migration` / `Update-Database`) | `docs/01-SETUP-GUIDE.md` §3 |
| C4 | Automatic migration on startup | `Data/DbSeeder.cs` (`Database.MigrateAsync()`), called from `Program.cs` |
| C5 | Role seeding (`Admin`, `Customer`) | `Data/DbSeeder.cs`, `Data/RoleConstants.cs` |
| C6 | Admin + demo customer seeding | `Data/DbSeeder.cs` |
| C7 | Category / brand / tag / product / image seeding | `Data/DbSeeder.cs` |
| C8 | Sample orders, reviews and wishlist seeding | `Data/DbSeeder.cs` |
| C9 | Idempotent seeding (no duplicates on restart) | `Data/DbSeeder.cs` (`if (!await ...AnyAsync())`) |

## D. Authentication and authorization

| ID | Requirement | Implementation |
|----|-------------|----------------|
| D1 | Identity registration with profile fields | `Controllers/AccountController.cs`, `Views/Account/Register.cshtml` |
| D2 | Login / logout with remember-me | `Controllers/AccountController.cs`, `Views/Account/Login.cshtml` |
| D3 | Password policy and lockout configuration | `Program.cs` (`AddIdentity` options) |
| D4 | Profile view and update | `Controllers/AccountController.cs`, `Views/Account/Profile.cshtml` |
| D5 | Change password | `Views/Account/ChangePassword.cshtml` |
| D6 | Forgot / reset password flow | `Views/Account/ForgotPassword.cshtml`, `Views/Account/ResetPassword.cshtml` |
| D7 | Role-based protection of the whole admin area | `[Authorize(Roles = RoleConstants.Admin)]` on every `Areas/Admin/Controllers/*.cs` |
| D8 | Customer-only pages protected | `[Authorize]` on Cart, Orders, Wishlist, Reviews controllers |
| D9 | Access denied page | `Views/Account/AccessDenied.cshtml` |
| D10 | Deactivated accounts blocked from signing in | `Controllers/AccountController.cs` (`IsActive` check) |
| D11 | Anti-forgery tokens on every state-changing POST | `@Html.AntiForgeryToken()` + `[ValidateAntiForgeryToken]` |

## E. Storefront features

| ID | Requirement | Implementation |
|----|-------------|----------------|
| E1 | Home page with hero, categories, featured, best sellers, brands, reviews | `Controllers/HomeController.cs`, `Views/Home/Index.cshtml` |
| E2 | Product catalogue with pagination | `Controllers/ProductsController.cs`, `Views/Products/Index.cshtml` |
| E3 | Keyword search (name, description, SKU, brand) | `Services/ProductService.cs` (`Where(...)`) |
| E4 | Filtering by category, brand, price range, unit, stock status | `Services/ProductService.cs`, `ViewModels/ProductViewModels.cs` |
| E5 | Sorting (newest, price, name, rating, popularity) | `Services/ProductService.cs` |
| E6 | Product details with gallery, tags, stock badge | `Views/Products/Details.cshtml` |
| E7 | Related products | `Services/ProductService.cs`, `Views/Products/Details.cshtml` |
| E8 | View counter | `Controllers/ProductsController.cs`, `Models/Product.cs` |
| E9 | Category and brand browsing pages | `Controllers/CategoriesController.cs`, `Controllers/BrandsController.cs` |
| E10 | Reusable product / category cards | `Views/Shared/_ProductCard.cshtml`, `_CategoryCard.cshtml` |
| E11 | About and Contact pages | `Views/Home/About.cshtml`, `Views/Home/Contact.cshtml` |
| E12 | Friendly error page | `Views/Home/Error.cshtml` |

## F. Cart, checkout and orders

| ID | Requirement | Implementation |
|----|-------------|----------------|
| F1 | Persistent per-user cart (one-to-one) | `Services/CartService.cs`, `Models/Cart.cs` |
| F2 | Add / update / remove / clear cart items | `Controllers/CartController.cs`, `Services/CartService.cs` |
| F3 | Stock validation before adding to cart | `Services/CartService.cs` |
| F4 | Cart summary totals, delivery fee, free-delivery threshold | `Services/CartService.cs`, `Views/Cart/Index.cshtml` |
| F5 | Cart badge in the navbar | `ViewComponents/CartSummaryViewComponent.cs` |
| F6 | Checkout form (address, phone, payment method, notes) | `Views/Cart/Checkout.cshtml`, `ViewModels/ShopViewModels.cs` |
| F7 | Order placement with transactional stock decrement | `Services/OrderService.cs` |
| F8 | Unique order number generation | `Services/OrderService.cs` |
| F9 | Order confirmation page | `Views/Orders/Confirmation.cshtml` |
| F10 | Order history and details | `Views/Orders/Index.cshtml`, `Views/Orders/Details.cshtml` |
| F11 | Order tracking timeline | `Views/Orders/Track.cshtml` |
| F12 | Customer order cancellation with stock restoration | `Controllers/OrdersController.cs`, `Services/OrderService.cs` |
| F13 | Payment methods (Cash on Delivery, Bank Transfer) | `Models/Enums.cs`, checkout view |

## G. Wishlist and reviews

| ID | Requirement | Implementation |
|----|-------------|----------------|
| G1 | Add / remove wishlist items without duplicates | `Services/WishlistService.cs` |
| G2 | Wishlist page and badge | `Views/Wishlist/Index.cshtml`, `ViewComponents/WishlistBadgeViewComponent.cs` |
| G3 | Move a wishlist item into the cart | `Controllers/WishlistController.cs` |
| G4 | Submit a rating (1–5) and comment | `Controllers/ProductsController.cs`, `Services/ReviewService.cs` |
| G5 | Only purchasers may review; one review per product | `Services/ReviewService.cs` |
| G6 | Only approved reviews are public | `Services/ReviewService.cs`, `Views/Products/Details.cshtml` |
| G7 | Customer can list and delete their own reviews | `Controllers/ReviewsController.cs`, `Views/Reviews/Index.cshtml` |
| G8 | Average rating and review count aggregation | `Services/ProductService.cs`, `Services/ReviewService.cs` |

## H. Admin CRUD and inventory

| ID | Requirement | Implementation |
|----|-------------|----------------|
| H1 | Product list with filters, thumbnails and pagination | `Areas/Admin/Controllers/ProductsController.cs`, `Areas/Admin/Views/Products/Index.cshtml` |
| H2 | Create product (with main image + multiple gallery files) | `Areas/Admin/Views/Products/Create.cshtml` |
| H3 | Edit product (replace main image, manage tags) | `Areas/Admin/Views/Products/Edit.cshtml` |
| H4 | Product details (read) | `Areas/Admin/Views/Products/Details.cshtml` |
| H5 | Delete product, or deactivate when order history exists | `Areas/Admin/Views/Products/Delete.cshtml`, `Services/ProductService.cs` |
| H6 | Gallery image add / delete / set-primary | `Areas/Admin/Controllers/ProductsController.cs` (`AddImage`, `DeleteImage`, `SetPrimaryImage`) |
| H7 | Category CRUD with image upload | `Areas/Admin/Controllers/CategoriesController.cs`, `Areas/Admin/Views/Categories/**` |
| H8 | Brand CRUD with logo upload | `Areas/Admin/Controllers/BrandsController.cs`, `Areas/Admin/Views/Brands/**` |
| H9 | Delete blocked while dependent products exist | `Services/CategoryService.cs`, `Services/BrandService.cs`, delete views |
| H10 | Inventory list with stock status and stock value | `Areas/Admin/Controllers/InventoryController.cs`, `Areas/Admin/Views/Inventory/Index.cshtml` |
| H11 | Inline quick stock update | `Areas/Admin/Controllers/InventoryController.cs` (`QuickUpdate`) |
| H12 | Detailed stock update form | `Areas/Admin/Views/Inventory/UpdateStock.cshtml` |
| H13 | Low stock / out of stock filters | `Services/InventoryService.cs`, inventory view filter buttons |
| H14 | Order management, status and payment status updates | `Areas/Admin/Controllers/OrdersController.cs`, `Areas/Admin/Views/Orders/**` |
| H15 | Customer management with activate/deactivate | `Areas/Admin/Controllers/CustomersController.cs`, `Areas/Admin/Views/Customers/**` |
| H16 | Review moderation (approve / unpublish / delete) | `Areas/Admin/Controllers/ReviewsController.cs`, `Areas/Admin/Views/Reviews/Index.cshtml` |

## I. Reporting (all values queried live)

| ID | Requirement | Implementation |
|----|-------------|----------------|
| I1 | Dashboard KPI cards | `Services/ReportService.cs`, `Areas/Admin/Views/Dashboard/Index.cshtml` |
| I2 | 14-day sales trend chart | `Services/ReportService.cs`, dashboard view |
| I3 | Orders grouped by status | `Services/ReportService.cs`, dashboard + order report |
| I4 | Sales report with date range, totals, AOV, items sold | `Areas/Admin/Views/Reports/Sales.cshtml` |
| I5 | Sales per product (quantity + revenue) | `Services/ReportService.cs` |
| I6 | Product report: best sellers, most viewed, low/out of stock, inventory value | `Areas/Admin/Views/Reports/Products.cshtml` |
| I7 | Customer report: totals, new this month, most active, highest spending | `Areas/Admin/Views/Reports/Customers.cshtml` |
| I8 | Order report with status breakdown and filterable list | `Areas/Admin/Views/Reports/Orders.cshtml` |
| I9 | Reports hub page | `Areas/Admin/Views/Reports/Index.cshtml` |

## J. LINQ technique showcase

| ID | Technique | Where to look |
|----|-----------|---------------|
| J1 | Filtering with `Where()` | `Services/ProductService.cs`, `Services/InventoryService.cs` |
| J2 | Column-level projection with `Select()` into view models | `Services/ProductService.cs` → `ProductListViewModel` |
| J3 | Eager loading with `Include()` / `ThenInclude()` | `Repositories/ProductRepository.cs`, `Repositories/OrderRepository.cs` |
| J4 | Grouping and aggregation (`GroupBy`, `Sum`, `Average`, `Count`) | `Services/ReportService.cs` |
| J5 | Ordering and paging (`OrderBy`, `Skip`, `Take`) | `Services/ProductService.cs` |
| J6 | Existence checks (`AnyAsync`) | `Services/ReviewService.cs`, `Services/WishlistService.cs`, `Data/DbSeeder.cs` |
| J7 | `AsNoTracking()` for read-only queries | `Repositories/Repository.cs`, service read paths |

## K. UI, reuse and static assets

| ID | Requirement | Implementation |
|----|-------------|----------------|
| K1 | Shared storefront layout | `Views/Shared/_Layout.cshtml` |
| K2 | Navbar, footer and flash-message partials | `Views/Shared/_Navbar.cshtml`, `_Footer.cshtml`, `_Alerts.cshtml` |
| K3 | Admin layout, sidebar and topbar | `Areas/Admin/Views/Shared/_AdminLayout.cshtml`, `_AdminSidebar.cshtml`, `_AdminTopbar.cshtml` |
| K4 | Reusable dashboard card partial | `Areas/Admin/Views/Shared/_DashboardCard.cshtml`, `Areas/Admin/Models/DashboardCardModel.cs` |
| K5 | View Components (cart badge, wishlist badge, category menu) | `ViewComponents/*.cs` + `Views/Shared/Components/**` |
| K6 | Client-side validation scripts | `Views/Shared/_ValidationScriptsPartial.cshtml` |
| K7 | Responsive industrial theme | `wwwroot/css/site.css` |
| K8 | Progressive enhancement scripts | `wwwroot/js/site.js` |
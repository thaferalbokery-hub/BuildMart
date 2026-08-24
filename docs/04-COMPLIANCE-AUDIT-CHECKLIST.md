# BuildMart — Final Compliance Audit Checklist

Use this checklist to verify the delivered system against the requirement set. Each row
names the artefact that proves compliance.

Legend: **[x]** implemented and verifiable in the repository.

---

## 1. Platform and project

- [x] ASP.NET Core MVC application targeting .NET 8 — `BuildMart/BuildMart.csproj`
- [x] MVC pattern respected (no business logic inside views) — `Controllers/`, `Services/`
- [x] Dependency injection used for every service and repository — `Program.cs`
- [x] Configuration externalised (connection string, seed credentials) — `appsettings.json`
- [x] Areas feature used for the administration back office — `Areas/Admin/`
- [x] Interface language is English and layout direction is LTR — `Views/Shared/_Layout.cshtml`

## 2. Database and Entity Framework Core

- [x] Code-First `DbContext` exposing every `DbSet` — `Data/ApplicationDbContext.cs`
- [x] Fluent API configuration inside `OnModelCreating`
- [x] One-to-one relationship implemented (`ApplicationUser` ↔ `Cart`)
- [x] One-to-many relationships implemented (Category/Brand → Products, Order → OrderItems, Product → Images/Reviews, Cart → CartItems)
- [x] Many-to-many relationship implemented through the explicit `ProductTag` join entity with a composite key
- [x] Delete behaviours chosen so order history can never be rewritten
- [x] Migration workflow documented and reproducible — `docs/01-SETUP-GUIDE.md` §3
- [x] Migrations applied automatically on startup — `Data/DbSeeder.cs`
- [x] Decimal precision configured for money columns — `Data/ApplicationDbContext.cs`

## 3. Seed data

- [x] Roles `Admin` and `Customer` seeded — `Data/RoleConstants.cs`, `Data/DbSeeder.cs`
- [x] Administrator account seeded from configuration
- [x] Demo customer account seeded from configuration
- [x] Categories, brands and tags seeded
- [x] Products seeded with price, discount, SKU, unit, weight and stock
- [x] Product gallery images seeded
- [x] Sample orders with order items seeded
- [x] Sample reviews and wishlist entries seeded
- [x] Seeding is idempotent — every block guarded by an `AnyAsync()` emptiness check

## 4. Authentication and authorization

- [x] ASP.NET Core Identity with a custom `ApplicationUser`
- [x] Registration collects full name, address and phone
- [x] Login, logout and remember-me
- [x] Change password, forgot password and reset password
- [x] Profile view and update
- [x] Admin area fully protected by `[Authorize(Roles = RoleConstants.Admin)]`
- [x] Customer-only pages protected by `[Authorize]`
- [x] Access-denied page provided
- [x] Deactivated accounts cannot sign in
- [x] Anti-forgery token on every state-changing POST

## 5. Storefront functionality

- [x] Home page with hero, categories, featured products, best sellers, brands and reviews
- [x] Product catalogue with pagination
- [x] Keyword search across name, description, SKU and brand
- [x] Filtering by category, brand, price range, unit and stock status
- [x] Sorting options
- [x] Product details page with image gallery, tags and stock badge
- [x] Related products section
- [x] Product view counter
- [x] Category browsing pages
- [x] Brand browsing pages
- [x] About page and Contact page
- [x] Custom error page

## 6. Cart, checkout and orders

- [x] Persistent per-user shopping cart
- [x] Add, update quantity, remove and clear operations
- [x] Stock validated before any cart mutation
- [x] Cart totals including delivery fee and free-delivery threshold
- [x] Live cart badge in the navigation bar
- [x] Checkout form with address, phone, payment method and notes
- [x] Order placement inside a database transaction
- [x] Stock decremented atomically on order placement
- [x] Unique human-readable order number
- [x] Order confirmation page
- [x] Order history list and order details page
- [x] Order tracking timeline
- [x] Customer cancellation restores stock
- [x] Two payment methods supported (Cash on Delivery, Bank Transfer)

## 7. Wishlist and reviews

- [x] Add to and remove from wishlist without duplicates
- [x] Wishlist page and navbar badge
- [x] Move a wishlist item into the cart
- [x] Rating (1–5) plus written comment
- [x] Only customers who purchased the product may review it
- [x] One review per customer per product
- [x] Only approved reviews are visible publicly
- [x] Customer can list and delete their own reviews
- [x] Average rating and review count aggregated from the database

## 8. Administration — full CRUD

- [x] Products: list, create, read, update, delete — `Areas/Admin/Views/Products/**`
- [x] Product deletion falls back to deactivation when order history exists
- [x] Product gallery: upload, delete, set primary
- [x] Categories: list, create, read, update, delete — `Areas/Admin/Views/Categories/**`
- [x] Brands: list, create, read, update, delete — `Areas/Admin/Views/Brands/**`
- [x] Deletion blocked while dependent products exist (categories and brands)
- [x] Orders: list, details, order-status update, payment-status update
- [x] Customers: list, details, activate/deactivate
- [x] Reviews: approve, unpublish, delete

## 9. Inventory management

- [x] Inventory list showing stock quantity, unit, price and stock value
- [x] Computed stock status (In Stock / Low Stock / Out of Stock)
- [x] Search and stock-level filters
- [x] Inline quick stock update
- [x] Dedicated detailed stock-update form
- [x] Negative stock rejected by validation
- [x] Inventory value aggregated across the catalogue
- [x] Stock alerts surfaced on the dashboard

## 10. Image handling

- [x] Product main image upload
- [x] Multiple gallery images per product
- [x] Category image upload
- [x] Brand logo upload
- [x] Extension allow-list enforced
- [x] Content type verified as `image/*`
- [x] Maximum size 5 MB enforced
- [x] File names replaced with GUIDs
- [x] Old file physically deleted on replace
- [x] Image files deleted with their owning entity
- [x] Upload folders created automatically
- [x] Graceful fallback rendering when an image is missing

## 11. Reporting (database-driven)

- [x] Dashboard KPI cards computed live
- [x] 14-day sales trend chart
- [x] Orders grouped by status with values
- [x] Sales report with a date-range filter
- [x] Total sales, order count, average order value and items sold
- [x] Sales per product with quantity and revenue
- [x] Best-selling products ranking
- [x] Most-viewed products ranking
- [x] Low stock and out of stock reports
- [x] Total inventory value
- [x] Customer report: totals, new this month, most active, highest spending
- [x] Order report with status breakdown and filterable list
- [x] No hard-coded figures anywhere in the reporting UI

## 12. LINQ requirements

- [x] `Where()` filtering
- [x] `Select()` column-level projection into view models
- [x] `Include()` / `ThenInclude()` eager loading
- [x] `GroupBy()` with `Sum` / `Average` / `Count` aggregation
- [x] `OrderBy()` with `Skip()` / `Take()` paging
- [x] `AnyAsync()` existence checks
- [x] `AsNoTracking()` on read-only queries

## 13. Views, reuse and assets

- [x] Shared storefront layout
- [x] Navbar, footer and flash-message partials
- [x] Reusable product and category card partials
- [x] Admin layout with sidebar and topbar
- [x] Reusable dashboard card partial with a strongly typed model
- [x] Three View Components (cart badge, wishlist badge, category menu)
- [x] Client-side validation scripts wired in
- [x] Responsive custom theme — `wwwroot/css/site.css`
- [x] Progressive-enhancement JavaScript — `wwwroot/js/site.js`
- [x] Empty-state messaging on every list page
- [x] Confirmation prompts before destructive actions

## 14. Validation and error handling

- [x] Data annotations on every input model
- [x] Server-side `ModelState` checks on every POST
- [x] Validation summaries and per-field messages in all forms
- [x] Business-rule messages surfaced through `TempData` alerts
- [x] `NotFound()` returned for missing entities
- [x] Global exception handler and error page

## 15. Documentation package

- [x] Setup and operations guide — `docs/01-SETUP-GUIDE.md`
- [x] Requirement-to-code traceability matrix — `docs/02-TRACEABILITY-MATRIX.md`
- [x] Technical defense guide — `docs/03-TECHNICAL-DEFENSE-GUIDE.md`
- [x] Final compliance audit checklist — this document
- [x] Project README with quick start — `README.md`
- [x] Architecture notes for maintainers — `.atoms/ARCHITECTURE.md`

---

## Verification run-through (manual smoke test)

1. Configure the connection string, run the migrations, start the application.
2. Confirm the home page renders categories, featured products and brands from seed data.
3. Search, filter and page through `/Products`; open a product and confirm the gallery.
4. Register a new customer; sign in; update the profile; change the password.
5. Add products to the cart, adjust quantities, attempt to exceed stock (must be refused).
6. Complete checkout; confirm the order number, the confirmation page and the stock decrease.
7. Cancel the order; confirm the stock is restored and the order shows `Cancelled`.
8. Add and remove wishlist items; move one into the cart.
9. Submit a review for a purchased product; confirm it stays hidden until approved.
10. Sign in as the administrator; walk through every admin menu item.
11. Create, edit and delete a product, a category and a brand; upload and remove images.
12. Update stock inline and through the detailed form; verify the dashboard alerts change.
13. Advance an order through its statuses; update the payment status.
14. Approve, unpublish and delete a review; verify the storefront reflects the change.
15. Open all four reports and confirm the numbers match the data you just created.
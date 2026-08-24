# BuildMart — Class Diagram and Database Schema

This diagram matches the implemented entities in `/Models` and the Fluent API configuration in
`Data/ApplicationDbContext.cs` exactly. `PK` = primary key, `FK` = foreign key.

---

## 1. Complete Class Diagram

```mermaid
classDiagram
    direction LR

    class ApplicationUser {
        +string Id  PK
        +string UserName
        +string Email
        +string PasswordHash
        +string PhoneNumber
        +string FullName
        +string Address
        +DateTime CreatedAt
        --navigation--
        +Cart Cart
        +ICollection~Order~ Orders
        +ICollection~Review~ Reviews
        +ICollection~Wishlist~ WishlistItems
    }

    class Category {
        +int Id  PK
        +string Name
        +string Description
        +string ImageUrl
        +bool IsActive
        +DateTime CreatedAt
        --navigation--
        +ICollection~Product~ Products
    }

    class Brand {
        +int Id  PK
        +string Name
        +string Description
        +string LogoUrl
        +bool IsActive
        --navigation--
        +ICollection~Product~ Products
    }

    class Product {
        +int Id  PK
        +string Name
        +string Description
        +decimal Price
        +decimal? DiscountPrice
        +int StockQuantity
        +ProductUnit Unit
        +string SKU
        +decimal Weight
        +string ImageUrl
        +bool IsFeatured
        +bool IsActive
        +int CategoryId  FK
        +int BrandId  FK
        +DateTime CreatedAt
        +DateTime? UpdatedAt
        +decimal EffectivePrice
        +string StockStatus
        --navigation--
        +Category Category
        +Brand Brand
        +ICollection~ProductImage~ ProductImages
        +ICollection~ProductTag~ ProductTags
        +ICollection~CartItem~ CartItems
        +ICollection~OrderItem~ OrderItems
        +ICollection~Review~ Reviews
        +ICollection~Wishlist~ WishlistItems
    }

    class ProductImage {
        +int Id  PK
        +string ImageUrl
        +int ProductId  FK
        +bool IsPrimary
        +DateTime CreatedAt
        --navigation--
        +Product Product
    }

    class Tag {
        +int Id  PK
        +string Name
        --navigation--
        +ICollection~ProductTag~ ProductTags
    }

    class ProductTag {
        +int ProductId  PK, FK
        +int TagId  PK, FK
        --navigation--
        +Product Product
        +Tag Tag
    }

    class Cart {
        +int Id  PK
        +string ApplicationUserId  FK, UNIQUE
        +DateTime CreatedAt
        --navigation--
        +ApplicationUser User
        +ICollection~CartItem~ CartItems
    }

    class CartItem {
        +int Id  PK
        +int CartId  FK
        +int ProductId  FK
        +int Quantity
        +decimal UnitPrice
        +decimal LineTotal
        --navigation--
        +Cart Cart
        +Product Product
    }

    class Order {
        +int Id  PK
        +string OrderNumber
        +string ApplicationUserId  FK
        +DateTime OrderDate
        +decimal TotalAmount
        +OrderStatus Status
        +string ShippingAddress
        +string PhoneNumber
        +string CustomerName
        +PaymentMethod PaymentMethod
        +PaymentStatus PaymentStatus
        +string Notes
        --navigation--
        +ApplicationUser User
        +ICollection~OrderItem~ OrderItems
    }

    class OrderItem {
        +int Id  PK
        +int OrderId  FK
        +int ProductId  FK
        +int Quantity
        +decimal UnitPrice
        +decimal TotalPrice
        --navigation--
        +Order Order
        +Product Product
    }

    class Review {
        +int Id  PK
        +int ProductId  FK
        +string ApplicationUserId  FK
        +int Rating
        +string Comment
        +DateTime CreatedAt
        +bool IsApproved
        --navigation--
        +Product Product
        +ApplicationUser User
    }

    class Wishlist {
        +int Id  PK
        +string ApplicationUserId  FK
        +int ProductId  FK
        +DateTime CreatedAt
        --navigation--
        +ApplicationUser User
        +Product Product
    }

    ApplicationUser "1" -- "1" Cart : one-to-one
    ApplicationUser "1" --> "0..*" Order : one-to-many
    ApplicationUser "1" --> "0..*" Review : one-to-many
    ApplicationUser "1" --> "0..*" Wishlist : one-to-many

    Category "1" --> "0..*" Product : one-to-many
    Brand "1" --> "0..*" Product : one-to-many

    Product "1" --> "0..*" ProductImage : one-to-many
    Product "1" --> "0..*" CartItem : one-to-many
    Product "1" --> "0..*" OrderItem : one-to-many
    Product "1" --> "0..*" Review : one-to-many
    Product "1" --> "0..*" Wishlist : one-to-many

    Product "1" --> "0..*" ProductTag
    Tag "1" --> "0..*" ProductTag
    Product "0..*" .. "0..*" Tag : many-to-many via ProductTag

    Cart "1" --> "0..*" CartItem : one-to-many
    Order "1" --> "0..*" OrderItem : one-to-many
```

---

## 2. Enumerations

```mermaid
classDiagram
    class ProductUnit {
        <<enumeration>>
        Piece
        Bag
        Box
        Meter
        SquareMeter
        Ton
        Kilogram
        Liter
    }
    class OrderStatus {
        <<enumeration>>
        Pending
        Confirmed
        Processing
        Shipped
        Delivered
        Cancelled
    }
    class PaymentMethod {
        <<enumeration>>
        CashOnDelivery
        BankTransfer
    }
    class PaymentStatus {
        <<enumeration>>
        Unpaid
        Paid
        Refunded
    }
```

---

## 3. Entity-Relationship Diagram (database schema)

```mermaid
erDiagram
    ASPNETUSERS ||--|| CARTS : "1:1 has"
    ASPNETUSERS ||--o{ ORDERS : "1:N places"
    ASPNETUSERS ||--o{ REVIEWS : "1:N writes"
    ASPNETUSERS ||--o{ WISHLISTS : "1:N saves"
    ASPNETUSERS }o--o{ ASPNETROLES : "via AspNetUserRoles"

    CATEGORIES ||--o{ PRODUCTS : "1:N contains"
    BRANDS     ||--o{ PRODUCTS : "1:N manufactures"

    PRODUCTS ||--o{ PRODUCTIMAGES : "1:N has"
    PRODUCTS ||--o{ CARTITEMS     : "1:N appears in"
    PRODUCTS ||--o{ ORDERITEMS    : "1:N sold as"
    PRODUCTS ||--o{ REVIEWS       : "1:N reviewed by"
    PRODUCTS ||--o{ WISHLISTS     : "1:N saved as"
    PRODUCTS ||--o{ PRODUCTTAGS   : "M:N join"
    TAGS     ||--o{ PRODUCTTAGS   : "M:N join"

    CARTS  ||--o{ CARTITEMS  : "1:N holds"
    ORDERS ||--o{ ORDERITEMS : "1:N contains"

    ASPNETUSERS {
        nvarchar450 Id PK
        nvarchar256 Email
        nvarchar100 FullName
        nvarchar250 Address
        nvarchar_max PhoneNumber
        datetime2 CreatedAt
    }
    CATEGORIES {
        int Id PK
        nvarchar100 Name UK
        nvarchar500 Description
        nvarchar255 ImageUrl
        bit IsActive
        datetime2 CreatedAt
    }
    BRANDS {
        int Id PK
        nvarchar100 Name UK
        nvarchar500 Description
        nvarchar255 LogoUrl
        bit IsActive
    }
    PRODUCTS {
        int Id PK
        nvarchar150 Name
        nvarchar2000 Description
        decimal18_2 Price
        decimal18_2 DiscountPrice
        int StockQuantity
        int Unit
        nvarchar50 SKU UK
        decimal18_3 Weight
        nvarchar255 ImageUrl
        bit IsFeatured
        bit IsActive
        int CategoryId FK
        int BrandId FK
        datetime2 CreatedAt
        datetime2 UpdatedAt
    }
    PRODUCTIMAGES {
        int Id PK
        nvarchar255 ImageUrl
        int ProductId FK
        bit IsPrimary
        datetime2 CreatedAt
    }
    TAGS {
        int Id PK
        nvarchar50 Name UK
    }
    PRODUCTTAGS {
        int ProductId PK_FK
        int TagId PK_FK
    }
    CARTS {
        int Id PK
        nvarchar450 ApplicationUserId FK_UK
        datetime2 CreatedAt
    }
    CARTITEMS {
        int Id PK
        int CartId FK
        int ProductId FK
        int Quantity
        decimal18_2 UnitPrice
    }
    ORDERS {
        int Id PK
        nvarchar30 OrderNumber
        nvarchar450 ApplicationUserId FK
        datetime2 OrderDate
        decimal18_2 TotalAmount
        int Status
        nvarchar250 ShippingAddress
        nvarchar30 PhoneNumber
        nvarchar100 CustomerName
        int PaymentMethod
        int PaymentStatus
        nvarchar500 Notes
    }
    ORDERITEMS {
        int Id PK
        int OrderId FK
        int ProductId FK
        int Quantity
        decimal18_2 UnitPrice
        decimal18_2 TotalPrice
    }
    REVIEWS {
        int Id PK
        int ProductId FK
        nvarchar450 ApplicationUserId FK
        int Rating
        nvarchar1000 Comment
        datetime2 CreatedAt
        bit IsApproved
    }
    WISHLISTS {
        int Id PK
        nvarchar450 ApplicationUserId FK
        int ProductId FK
        datetime2 CreatedAt
    }
```

---

## 4. Relationship matrix

| # | Type | Principal | Dependent | Fluent API location | On delete |
|---|---|---|---|---|---|
| 1 | **1:1** | `ApplicationUser` | `Cart` | `ConfigureUser` | Cascade |
| 2 | 1:N | `Category` | `Product` | `ConfigureProduct` | Restrict |
| 3 | 1:N | `Brand` | `Product` | `ConfigureProduct` | Restrict |
| 4 | 1:N | `Product` | `ProductImage` | `ConfigureProductImage` | Cascade |
| 5 | 1:N | `Product` | `CartItem` | `ConfigureCart` | Cascade |
| 6 | 1:N | `Product` | `OrderItem` | `ConfigureOrder` | Restrict |
| 7 | 1:N | `Product` | `Review` | `ConfigureReview` | Cascade |
| 8 | 1:N | `Product` | `Wishlist` | `ConfigureWishlist` | Cascade |
| 9 | 1:N | `ApplicationUser` | `Order` | `ConfigureOrder` | Restrict |
| 10 | 1:N | `ApplicationUser` | `Review` | `ConfigureReview` | Cascade |
| 11 | 1:N | `ApplicationUser` | `Wishlist` | `ConfigureWishlist` | Cascade |
| 12 | 1:N | `Cart` | `CartItem` | `ConfigureCart` | Cascade |
| 13 | 1:N | `Order` | `OrderItem` | `ConfigureOrder` | Cascade |
| 14 | **M:N** | `Product` | `Tag` (via `ProductTag`) | `ConfigureProductTag` | Cascade both sides |

## 5. Unique constraints and indexes

| Table | Index | Purpose |
|---|---|---|
| `Categories` | unique `Name` | no duplicate categories |
| `Brands` | unique `Name` | no duplicate brands |
| `Tags` | unique `Name` | no duplicate tags |
| `Products` | unique `SKU` | warehouse identity |
| `Products` | `CategoryId`, `BrandId`, `IsActive`, `IsFeatured` | filter performance |
| `Carts` | **unique** `ApplicationUserId` | enforces the 1:1 with the user |
| `CartItems` | unique (`CartId`, `ProductId`) | one line per product per cart |
| `Wishlists` | unique (`ApplicationUserId`, `ProductId`) | **prevents duplicate wishlist entries** |
| `Reviews` | unique (`ProductId`, `ApplicationUserId`) | one review per customer per product |
| `Orders` | unique `OrderNumber`; index `ApplicationUserId`, `Status`, `OrderDate` | lookup and reporting |
| `ProductTags` | composite PK (`ProductId`, `TagId`) | join-table identity |
using BuildMart.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BuildMart.Data
{
    /// <summary>
    /// Automatic database seeding. Runs on application start from Program.cs:
    /// applies pending migrations, then inserts roles, default users and realistic
    /// building-material demo data (categories, brands, products, tags, images,
    /// customers, orders, order items, reviews and wishlist entries).
    /// Every step is idempotent, so restarting the application never duplicates data.
    /// </summary>
    public static class DbSeeder
    {
        /// <summary>Static image that is guaranteed to exist under wwwroot/images.</summary>
        private const string PlaceholderImageUrl = "/images/product-placeholder.svg";

        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            try
            {
                // When migration files exist in the project we apply them; otherwise the
                // schema is created directly from the model so a fresh clone always runs.
                if (context.Database.GetMigrations().Any())
                {
                    await context.Database.MigrateAsync();
                }
                else
                {
                    await context.Database.EnsureCreatedAsync();
                }

                await SeedRolesAsync(roleManager);
                var admin = await SeedAdminAsync(userManager, configuration);
                var customer = await SeedDefaultCustomerAsync(userManager, context, configuration);
                var extraCustomers = await SeedSampleCustomersAsync(userManager, context);

                await SeedCategoriesAsync(context);
                await SeedBrandsAsync(context);
                await SeedTagsAsync(context);
                await SeedProductsAsync(context);
                await SeedProductTagsAsync(context);
                await SeedProductImagesAsync(context);

                var allCustomers = new List<ApplicationUser>();
                if (customer != null) allCustomers.Add(customer);
                allCustomers.AddRange(extraCustomers);

                await SeedOrdersAsync(context, allCustomers);
                await SeedReviewsAsync(context, allCustomers);
                await SeedWishlistAsync(context, allCustomers);

                logger.LogInformation("BuildMart seed data verified successfully.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while seeding the BuildMart database.");
                throw;
            }
        }

        // ------------------------------------------------------------------
        // Roles: Admin and Customer
        // ------------------------------------------------------------------
        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            foreach (var role in RoleConstants.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        // ------------------------------------------------------------------
        // Default administrator: admin@buildmart.com
        // ------------------------------------------------------------------
        private static async Task<ApplicationUser> SeedAdminAsync(
            UserManager<ApplicationUser> userManager, IConfiguration configuration)
        {
            var email = configuration["SeedSettings:AdminEmail"] ?? "admin@buildmart.com";
            var password = configuration["SeedSettings:AdminPassword"] ?? "Admin@123";

            var admin = await userManager.FindByEmailAsync(email);
            if (admin != null)
            {
                return admin;
            }

            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "BuildMart Administrator",
                PhoneNumber = "+1 (800) 555-0142",
                Address = "1200 Industrial Parkway, Springfield, IL 62701",
                CreatedAt = DateTime.UtcNow.AddMonths(-8)
            };

            var result = await userManager.CreateAsync(admin, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, RoleConstants.Admin);
                return admin;
            }

            return null;
        }

        // ------------------------------------------------------------------
        // Default customer: customer@buildmart.com (with its 1:1 cart)
        // ------------------------------------------------------------------
        private static async Task<ApplicationUser> SeedDefaultCustomerAsync(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IConfiguration configuration)
        {
            var email = configuration["SeedSettings:CustomerEmail"] ?? "customer@buildmart.com";
            var password = configuration["SeedSettings:CustomerPassword"] ?? "Customer@123";

            var customer = await userManager.FindByEmailAsync(email);
            if (customer == null)
            {
                customer = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = "James Carter",
                    PhoneNumber = "+1 (312) 555-0188",
                    Address = "45 Riverside Avenue, Chicago, IL 60601",
                    CreatedAt = DateTime.UtcNow.AddMonths(-6)
                };

                var result = await userManager.CreateAsync(customer, password);
                if (!result.Succeeded)
                {
                    return null;
                }

                await userManager.AddToRoleAsync(customer, RoleConstants.Customer);
            }

            await EnsureCartAsync(context, customer.Id);
            return customer;
        }

        // ------------------------------------------------------------------
        // Additional sample customers
        // ------------------------------------------------------------------
        private static async Task<List<ApplicationUser>> SeedSampleCustomersAsync(
            UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            var samples = new[]
            {
                new { Email = "michael.brooks@example.com", Name = "Michael Brooks", Phone = "+1 (214) 555-0113", Address = "78 Foundry Street, Dallas, TX 75201", MonthsAgo = 5 },
                new { Email = "sarah.mitchell@example.com", Name = "Sarah Mitchell", Phone = "+1 (415) 555-0177", Address = "310 Harbor View Road, San Francisco, CA 94105", MonthsAgo = 4 },
                new { Email = "daniel.reed@example.com", Name = "Daniel Reed", Phone = "+1 (720) 555-0134", Address = "92 Granite Lane, Denver, CO 80202", MonthsAgo = 3 },
                new { Email = "laura.hayes@example.com", Name = "Laura Hayes", Phone = "+1 (602) 555-0159", Address = "1550 Desert Ridge Drive, Phoenix, AZ 85004", MonthsAgo = 2 },
                new { Email = "omar.khalid@example.com", Name = "Omar Khalid", Phone = "+1 (713) 555-0192", Address = "24 Steelworks Boulevard, Houston, TX 77002", MonthsAgo = 1 }
            };

            var created = new List<ApplicationUser>();

            foreach (var sample in samples)
            {
                var existing = await userManager.FindByEmailAsync(sample.Email);
                if (existing != null)
                {
                    created.Add(existing);
                    await EnsureCartAsync(context, existing.Id);
                    continue;
                }

                var user = new ApplicationUser
                {
                    UserName = sample.Email,
                    Email = sample.Email,
                    EmailConfirmed = true,
                    FullName = sample.Name,
                    PhoneNumber = sample.Phone,
                    Address = sample.Address,
                    CreatedAt = DateTime.UtcNow.AddMonths(-sample.MonthsAgo)
                };

                var result = await userManager.CreateAsync(user, "Customer@123");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, RoleConstants.Customer);
                    await EnsureCartAsync(context, user.Id);
                    created.Add(user);
                }
            }

            return created;
        }

        /// <summary>Creates the One-to-One cart for a user when it does not exist yet.</summary>
        private static async Task EnsureCartAsync(ApplicationDbContext context, string userId)
        {
            if (!await context.Carts.AnyAsync(c => c.ApplicationUserId == userId))
            {
                context.Carts.Add(new Cart { ApplicationUserId = userId, CreatedAt = DateTime.UtcNow });
                await context.SaveChangesAsync();
            }
        }

        // ------------------------------------------------------------------
        // 12 building material categories
        // ------------------------------------------------------------------
        private static async Task SeedCategoriesAsync(ApplicationDbContext context)
        {
            if (await context.Categories.AnyAsync())
            {
                return;
            }

            var categories = new List<Category>
            {
                new Category { Name = "Cement", Description = "Portland cement, rapid-set cement and specialty binders for foundations, slabs and structural concrete work." },
                new Category { Name = "Steel", Description = "Reinforcement bars, structural beams, mesh sheets and steel sections for load-bearing construction." },
                new Category { Name = "Bricks", Description = "Clay bricks, fire bricks and facing bricks for load-bearing walls, partitions and decorative facades." },
                new Category { Name = "Blocks", Description = "Concrete blocks, hollow blocks and lightweight AAC blocks for fast and economical wall construction." },
                new Category { Name = "Sand", Description = "Washed river sand, plaster sand and fine silica sand for concrete mixes, mortar and screeds." },
                new Category { Name = "Gravel", Description = "Crushed stone, aggregate and pea gravel for concrete production, drainage layers and driveways." },
                new Category { Name = "Tiles", Description = "Ceramic, porcelain and natural stone tiles for floors, walls, bathrooms and outdoor terraces." },
                new Category { Name = "Paint", Description = "Interior and exterior paints, primers, waterproof coatings and protective industrial finishes." },
                new Category { Name = "Plumbing", Description = "PVC and PPR pipes, fittings, valves, water tanks and complete drainage accessories." },
                new Category { Name = "Electrical Materials", Description = "Cables, conduits, distribution boards, breakers, switches and sockets for building installations." },
                new Category { Name = "Tools", Description = "Hand tools and power tools for masonry, carpentry, concrete work and general site operations." },
                new Category { Name = "Insulation", Description = "Thermal and acoustic insulation boards, rolls and membranes for roofs, walls and floors." }
            };

            foreach (var category in categories)
            {
                category.IsActive = true;
                category.CreatedAt = DateTime.UtcNow.AddMonths(-7);
            }

            context.Categories.AddRange(categories);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // 6 brands
        // ------------------------------------------------------------------
        private static async Task SeedBrandsAsync(ApplicationDbContext context)
        {
            if (await context.Brands.AnyAsync())
            {
                return;
            }

            var brands = new List<Brand>
            {
                new Brand { Name = "IronCore Industries", Description = "Structural steel and reinforcement specialist serving large-scale infrastructure projects since 1974." },
                new Brand { Name = "TerraMix", Description = "Manufacturer of cement, mortar and dry-mix concrete products engineered for consistent strength." },
                new Brand { Name = "StoneCraft", Description = "Producer of premium bricks, blocks and natural stone finishes for residential and commercial builds." },
                new Brand { Name = "AquaFlow Systems", Description = "Plumbing and water management systems including pressure pipes, fittings and valves." },
                new Brand { Name = "VoltLine", Description = "Electrical installation materials manufactured to international safety and performance standards." },
                new Brand { Name = "ProGrip Tools", Description = "Professional-grade hand and power tools built for daily use on demanding construction sites." }
            };

            foreach (var brand in brands)
            {
                brand.IsActive = true;
                brand.CreatedAt = DateTime.UtcNow.AddMonths(-7);
            }

            context.Brands.AddRange(brands);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // Tags for the Many-to-Many relationship
        // ------------------------------------------------------------------
        private static async Task SeedTagsAsync(ApplicationDbContext context)
        {
            if (await context.Tags.AnyAsync())
            {
                return;
            }

            var tags = new[]
            {
                "Heavy Duty", "Waterproof", "Premium", "Outdoor", "Indoor",
                "Construction", "Professional", "Fire Resistant", "Eco Friendly", "Best Seller"
            };

            context.Tags.AddRange(tags.Select(t => new Tag { Name = t }));
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // 24 realistic building material products
        // ------------------------------------------------------------------
        private static async Task SeedProductsAsync(ApplicationDbContext context)
        {
            if (await context.Products.AnyAsync())
            {
                return;
            }

            var categories = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);
            var brands = await context.Brands.ToDictionaryAsync(b => b.Name, b => b.Id);

            var products = new List<Product>
            {
                new Product { Name = "Portland Cement Type I - 50 kg Bag", Description = "General purpose Portland cement suitable for concrete, mortar, plaster and grout. Delivers a consistent 42.5 MPa compressive strength and complies with international standards for structural work.", Price = 9.50m, DiscountPrice = 8.75m, StockQuantity = 850, Unit = ProductUnit.Bag, SKU = "CEM-PC1-50", Weight = 50m, IsFeatured = true, CategoryName = "Cement", BrandName = "TerraMix", ViewCount = 412 },
                new Product { Name = "Rapid Hardening Cement - 50 kg Bag", Description = "Fast-setting cement designed for repair works, precast elements and cold weather concreting where early strength gain is essential for tight schedules.", Price = 12.90m, StockQuantity = 340, Unit = ProductUnit.Bag, SKU = "CEM-RHC-50", Weight = 50m, CategoryName = "Cement", BrandName = "TerraMix", ViewCount = 187 },
                new Product { Name = "White Cement - 25 kg Bag", Description = "High-brightness white cement used for decorative finishes, tile grouting, terrazzo and architectural precast elements requiring a clean appearance.", Price = 18.40m, StockQuantity = 120, Unit = ProductUnit.Bag, SKU = "CEM-WHT-25", Weight = 25m, CategoryName = "Cement", BrandName = "TerraMix", ViewCount = 96 },

                new Product { Name = "Reinforcement Steel Bar 12 mm - Grade 60", Description = "Deformed reinforcement bar with a 12 mm diameter and Grade 60 yield strength. Ideal for slabs, columns, beams and foundation reinforcement cages.", Price = 685.00m, DiscountPrice = 649.00m, StockQuantity = 42, Unit = ProductUnit.Ton, SKU = "STL-RB12-G60", Weight = 1000m, IsFeatured = true, CategoryName = "Steel", BrandName = "IronCore Industries", ViewCount = 523 },
                new Product { Name = "Reinforcement Steel Bar 16 mm - Grade 60", Description = "Heavy gauge 16 mm deformed bar for primary structural reinforcement in high-load columns, retaining walls and bridge decks.", Price = 672.00m, StockQuantity = 28, Unit = ProductUnit.Ton, SKU = "STL-RB16-G60", Weight = 1000m, CategoryName = "Steel", BrandName = "IronCore Industries", ViewCount = 301 },
                new Product { Name = "Welded Steel Mesh Sheet 6 mm - 2.4 x 6 m", Description = "Factory-welded reinforcement mesh sheet that speeds up slab and screed reinforcement while ensuring accurate bar spacing throughout the pour.", Price = 46.75m, StockQuantity = 210, Unit = ProductUnit.Piece, SKU = "STL-MSH-6MM", Weight = 42m, CategoryName = "Steel", BrandName = "IronCore Industries", ViewCount = 164 },
                new Product { Name = "Galvanized Steel I-Beam 200 mm", Description = "Hot-dip galvanized structural I-beam for mezzanines, steel frames and industrial roof structures with excellent corrosion resistance.", Price = 128.00m, StockQuantity = 8, Unit = ProductUnit.Meter, SKU = "STL-IBM-200", Weight = 26m, CategoryName = "Steel", BrandName = "IronCore Industries", ViewCount = 142 },

                new Product { Name = "Red Clay Brick - Standard 230 x 110 x 76 mm", Description = "Traditional fired clay brick offering strong compressive resistance and low water absorption for load-bearing walls and exposed brickwork.", Price = 0.42m, StockQuantity = 24000, Unit = ProductUnit.Piece, SKU = "BRK-RED-STD", Weight = 2.7m, IsFeatured = true, CategoryName = "Bricks", BrandName = "StoneCraft", ViewCount = 388 },
                new Product { Name = "Fire Brick - High Alumina", Description = "Refractory brick rated for continuous exposure up to 1400 °C. Used in furnaces, kilns, chimneys, boiler linings and outdoor pizza ovens.", Price = 3.85m, StockQuantity = 1600, Unit = ProductUnit.Piece, SKU = "BRK-FIRE-HA", Weight = 3.4m, CategoryName = "Bricks", BrandName = "StoneCraft", ViewCount = 121 },
                new Product { Name = "Facing Brick - Charcoal Finish", Description = "Architectural facing brick with a smooth charcoal surface for contemporary facades, feature walls and landscaping details.", Price = 1.15m, DiscountPrice = 0.98m, StockQuantity = 9500, Unit = ProductUnit.Piece, SKU = "BRK-FAC-CHR", Weight = 2.9m, CategoryName = "Bricks", BrandName = "StoneCraft", ViewCount = 205 },

                new Product { Name = "Hollow Concrete Block 200 mm", Description = "Load-bearing hollow concrete block that reduces wall weight while maintaining structural strength and simplifying service routing.", Price = 1.68m, StockQuantity = 7200, Unit = ProductUnit.Piece, SKU = "BLK-HOL-200", Weight = 18m, CategoryName = "Blocks", BrandName = "StoneCraft", ViewCount = 276 },
                new Product { Name = "AAC Lightweight Block 100 mm", Description = "Autoclaved aerated concrete block delivering excellent thermal insulation, fire resistance and fast installation for internal partitions.", Price = 2.95m, StockQuantity = 3100, Unit = ProductUnit.Piece, SKU = "BLK-AAC-100", Weight = 8.5m, IsFeatured = true, CategoryName = "Blocks", BrandName = "StoneCraft", ViewCount = 314 },

                new Product { Name = "Washed River Sand", Description = "Graded and washed river sand with low silt content, suitable for structural concrete, mortar and plaster mixes.", Price = 32.50m, StockQuantity = 180, Unit = ProductUnit.Ton, SKU = "SND-RIV-WSH", Weight = 1000m, CategoryName = "Sand", BrandName = "TerraMix", ViewCount = 259 },
                new Product { Name = "Fine Plaster Sand", Description = "Finely screened sand that produces smooth wall renders and skim coats with minimal shrinkage cracking.", Price = 28.90m, StockQuantity = 145, Unit = ProductUnit.Ton, SKU = "SND-PLS-FIN", Weight = 1000m, CategoryName = "Sand", BrandName = "TerraMix", ViewCount = 133 },

                new Product { Name = "Crushed Stone Aggregate 20 mm", Description = "Angular crushed stone aggregate for structural concrete, road bases and drainage layers with excellent interlock characteristics.", Price = 26.75m, DiscountPrice = 24.50m, StockQuantity = 240, Unit = ProductUnit.Ton, SKU = "GRV-CRS-20", Weight = 1000m, CategoryName = "Gravel", BrandName = "TerraMix", ViewCount = 198 },
                new Product { Name = "Decorative Pea Gravel 10 mm", Description = "Rounded pea gravel for pathways, garden beds, exposed aggregate finishes and drainage around foundations.", Price = 34.20m, StockQuantity = 0, Unit = ProductUnit.Ton, SKU = "GRV-PEA-10", Weight = 1000m, CategoryName = "Gravel", BrandName = "TerraMix", ViewCount = 88 },

                new Product { Name = "Porcelain Floor Tile 60 x 60 cm - Matte Grey", Description = "Rectified porcelain floor tile with a matte anti-slip surface, very low water absorption and high resistance to abrasion.", Price = 21.80m, DiscountPrice = 18.95m, StockQuantity = 1450, Unit = ProductUnit.SquareMeter, SKU = "TIL-POR-6060", Weight = 22m, IsFeatured = true, CategoryName = "Tiles", BrandName = "StoneCraft", ViewCount = 467 },
                new Product { Name = "Ceramic Wall Tile 30 x 60 cm - Gloss White", Description = "Glazed ceramic wall tile for bathrooms and kitchens, easy to clean and resistant to moisture and household chemicals.", Price = 13.40m, StockQuantity = 2100, Unit = ProductUnit.SquareMeter, SKU = "TIL-CER-3060", Weight = 15m, CategoryName = "Tiles", BrandName = "StoneCraft", ViewCount = 291 },
                new Product { Name = "Anti-Slip Outdoor Tile 40 x 40 cm", Description = "Frost-resistant outdoor tile with a textured R11 anti-slip surface for terraces, pool surrounds and external staircases.", Price = 24.60m, StockQuantity = 6, Unit = ProductUnit.SquareMeter, SKU = "TIL-OUT-4040", Weight = 25m, CategoryName = "Tiles", BrandName = "StoneCraft", ViewCount = 156 },

                new Product { Name = "Interior Acrylic Emulsion Paint - 20 L", Description = "Low-odour acrylic emulsion with high opacity and a washable matte finish for interior walls and ceilings.", Price = 68.90m, StockQuantity = 260, Unit = ProductUnit.Liter, SKU = "PNT-INT-20L", Weight = 24m, CategoryName = "Paint", BrandName = "TerraMix", ViewCount = 233 },
                new Product { Name = "Exterior Weatherproof Paint - 20 L", Description = "UV-stable exterior coating with elastomeric properties that bridge hairline cracks and repel driving rain.", Price = 89.50m, DiscountPrice = 79.90m, StockQuantity = 180, Unit = ProductUnit.Liter, SKU = "PNT-EXT-20L", Weight = 25m, IsFeatured = true, CategoryName = "Paint", BrandName = "TerraMix", ViewCount = 344 },
                new Product { Name = "Cementitious Waterproof Coating - 25 kg", Description = "Two-component cementitious waterproofing slurry for basements, water tanks, wet rooms and roof decks.", Price = 54.30m, StockQuantity = 95, Unit = ProductUnit.Bag, SKU = "PNT-WPF-25", Weight = 25m, CategoryName = "Paint", BrandName = "TerraMix", ViewCount = 174 },

                new Product { Name = "PPR Hot Water Pipe 25 mm - 4 m Length", Description = "Polypropylene random copolymer pipe rated for continuous hot water service with heat-fused joints and a long service life.", Price = 8.95m, StockQuantity = 620, Unit = ProductUnit.Piece, SKU = "PLM-PPR-25", Weight = 1.6m, CategoryName = "Plumbing", BrandName = "AquaFlow Systems", ViewCount = 219 },
                new Product { Name = "PVC Drainage Pipe 110 mm - 3 m Length", Description = "Rigid PVC drainage pipe for soil and waste stacks, offering smooth internal walls and secure solvent-welded joints.", Price = 14.20m, StockQuantity = 380, Unit = ProductUnit.Piece, SKU = "PLM-PVC-110", Weight = 4.2m, CategoryName = "Plumbing", BrandName = "AquaFlow Systems", ViewCount = 186 },
                new Product { Name = "Brass Gate Valve 1 inch", Description = "Forged brass gate valve with a non-rising stem for reliable isolation on domestic and light commercial water lines.", Price = 16.75m, StockQuantity = 4, Unit = ProductUnit.Piece, SKU = "PLM-VLV-1IN", Weight = 0.9m, CategoryName = "Plumbing", BrandName = "AquaFlow Systems", ViewCount = 112 },

                new Product { Name = "Copper Electrical Cable 2.5 mm² - 100 m Roll", Description = "Single-core PVC insulated copper cable for lighting and socket circuits, manufactured to strict conductivity tolerances.", Price = 74.60m, StockQuantity = 145, Unit = ProductUnit.Roll, SKU = "ELC-CBL-25", Weight = 12m, IsFeatured = true, CategoryName = "Electrical Materials", BrandName = "VoltLine", ViewCount = 358 },
                new Product { Name = "Miniature Circuit Breaker 32 A", Description = "Type C miniature circuit breaker with a 6 kA breaking capacity for distribution boards in residential and commercial buildings.", Price = 11.30m, StockQuantity = 320, Unit = ProductUnit.Piece, SKU = "ELC-MCB-32A", Weight = 0.2m, CategoryName = "Electrical Materials", BrandName = "VoltLine", ViewCount = 197 },
                new Product { Name = "PVC Electrical Conduit 20 mm - 3 m", Description = "Impact-resistant PVC conduit for concealed and surface wiring, halogen free and self-extinguishing.", Price = 3.15m, StockQuantity = 890, Unit = ProductUnit.Piece, SKU = "ELC-CND-20", Weight = 0.6m, CategoryName = "Electrical Materials", BrandName = "VoltLine", ViewCount = 128 },

                new Product { Name = "Heavy Duty Cordless Rotary Hammer 20 V", Description = "Brushless cordless rotary hammer with SDS-Plus chuck, vibration control and three operating modes for concrete drilling and chiselling.", Price = 289.00m, DiscountPrice = 259.00m, StockQuantity = 34, Unit = ProductUnit.Piece, SKU = "TLS-RHM-20V", Weight = 3.8m, IsFeatured = true, CategoryName = "Tools", BrandName = "ProGrip Tools", ViewCount = 486 },
                new Product { Name = "Professional Bricklayer Trowel 11 inch", Description = "Forged carbon steel trowel with a soft-grip handle, balanced for long plastering and bricklaying sessions.", Price = 19.45m, StockQuantity = 210, Unit = ProductUnit.Piece, SKU = "TLS-TRW-11", Weight = 0.5m, CategoryName = "Tools", BrandName = "ProGrip Tools", ViewCount = 143 },
                new Product { Name = "Concrete Mixer 350 L - Electric", Description = "Portable electric concrete mixer with a 350 litre drum, reinforced gearbox and tow handles for on-site batching.", Price = 1240.00m, StockQuantity = 7, Unit = ProductUnit.Piece, SKU = "TLS-MIX-350", Weight = 185m, CategoryName = "Tools", BrandName = "ProGrip Tools", ViewCount = 267 },

                new Product { Name = "Rock Wool Insulation Roll 50 mm - 10 m²", Description = "Non-combustible mineral wool insulation roll providing both thermal and acoustic performance for roofs and partition walls.", Price = 43.80m, StockQuantity = 165, Unit = ProductUnit.Roll, SKU = "INS-RWL-50", Weight = 14m, CategoryName = "Insulation", BrandName = "TerraMix", ViewCount = 172 },
                new Product { Name = "Extruded Polystyrene Board 50 mm", Description = "High-compression XPS insulation board with closed-cell structure for foundations, flat roofs and cold-store floors.", Price = 11.60m, DiscountPrice = 9.95m, StockQuantity = 480, Unit = ProductUnit.SquareMeter, SKU = "INS-XPS-50", Weight = 1.8m, CategoryName = "Insulation", BrandName = "TerraMix", ViewCount = 214 },
                new Product { Name = "Bituminous Waterproof Membrane - 10 m Roll", Description = "Torch-applied SBS modified bituminous membrane with polyester reinforcement for roof and basement waterproofing.", Price = 96.40m, StockQuantity = 0, Unit = ProductUnit.Roll, SKU = "INS-BIT-10R", Weight = 42m, CategoryName = "Insulation", BrandName = "TerraMix", ViewCount = 159 }
            };

            var entities = products.Select((p, index) => new Product
            {
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                DiscountPrice = p.DiscountPrice,
                StockQuantity = p.StockQuantity,
                Unit = p.Unit,
                SKU = p.SKU,
                Weight = p.Weight,
                IsFeatured = p.IsFeatured,
                IsActive = true,
                ViewCount = p.ViewCount,
                CategoryId = categories[p.CategoryName],
                BrandId = brands[p.BrandName],
                CreatedAt = DateTime.UtcNow.AddDays(-(150 - index * 3)),
                // Points at a real static asset so catalog cards never show a broken image.
                // Administrators replace it with a photo through the product image CRUD screens.
                ImageUrl = PlaceholderImageUrl
            }).ToList();

            context.Products.AddRange(entities);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // ProductTag join rows (Many-to-Many)
        // ------------------------------------------------------------------
        private static async Task SeedProductTagsAsync(ApplicationDbContext context)
        {
            if (await context.ProductTags.AnyAsync())
            {
                return;
            }

            var tags = await context.Tags.ToDictionaryAsync(t => t.Name, t => t.Id);
            var products = await context.Products
                .Include(p => p.Category)
                .ToListAsync();

            var joins = new List<ProductTag>();

            void Link(Product product, params string[] tagNames)
            {
                foreach (var name in tagNames)
                {
                    if (tags.TryGetValue(name, out var tagId) &&
                        !joins.Any(j => j.ProductId == product.Id && j.TagId == tagId))
                    {
                        joins.Add(new ProductTag { ProductId = product.Id, TagId = tagId });
                    }
                }
            }

            foreach (var product in products)
            {
                Link(product, "Construction");

                if (product.IsFeatured)
                {
                    Link(product, "Premium", "Best Seller");
                }

                switch (product.Category.Name)
                {
                    case "Cement":
                    case "Steel":
                        Link(product, "Heavy Duty", "Professional");
                        break;
                    case "Bricks":
                        Link(product, "Heavy Duty", "Fire Resistant", "Outdoor");
                        break;
                    case "Blocks":
                        Link(product, "Heavy Duty", "Eco Friendly");
                        break;
                    case "Sand":
                    case "Gravel":
                        Link(product, "Outdoor", "Heavy Duty");
                        break;
                    case "Tiles":
                        Link(product, "Indoor", "Premium");
                        break;
                    case "Paint":
                        Link(product, "Waterproof", "Indoor", "Outdoor");
                        break;
                    case "Plumbing":
                        Link(product, "Waterproof", "Professional");
                        break;
                    case "Electrical Materials":
                        Link(product, "Professional", "Indoor");
                        break;
                    case "Tools":
                        Link(product, "Professional", "Heavy Duty");
                        break;
                    case "Insulation":
                        Link(product, "Eco Friendly", "Fire Resistant", "Waterproof");
                        break;
                }
            }

            context.ProductTags.AddRange(joins);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // Product gallery images (records; physical files are uploaded by the admin)
        // ------------------------------------------------------------------
        private static async Task SeedProductImagesAsync(ApplicationDbContext context)
        {
            if (await context.ProductImages.AnyAsync())
            {
                return;
            }

            var products = await context.Products.ToListAsync();
            var images = new List<ProductImage>();

            foreach (var product in products)
            {
                // Only URLs that really resolve under wwwroot are seeded, so the storefront
                // never renders a broken image. Administrators replace this record with a
                // real photograph through the product image CRUD screens.
                images.Add(new ProductImage
                {
                    ProductId = product.Id,
                    ImageUrl = PlaceholderImageUrl,
                    IsPrimary = true,
                    CreatedAt = product.CreatedAt
                });
            }

            context.ProductImages.AddRange(images);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // Sample orders and order items
        // ------------------------------------------------------------------
        private static async Task SeedOrdersAsync(ApplicationDbContext context, List<ApplicationUser> customers)
        {
            if (await context.Orders.AnyAsync() || !customers.Any())
            {
                return;
            }

            var products = await context.Products
                .Where(p => p.IsActive)
                .OrderBy(p => p.Id)
                .ToListAsync();

            if (!products.Any())
            {
                return;
            }

            var statuses = new[]
            {
                OrderStatus.Delivered, OrderStatus.Delivered, OrderStatus.Shipped,
                OrderStatus.Processing, OrderStatus.Confirmed, OrderStatus.Pending,
                OrderStatus.Delivered, OrderStatus.Cancelled, OrderStatus.Delivered,
                OrderStatus.Pending, OrderStatus.Shipped, OrderStatus.Delivered
            };

            var random = new Random(20260823);
            var orders = new List<Order>();

            for (var i = 0; i < statuses.Length; i++)
            {
                var customer = customers[i % customers.Count];
                var status = statuses[i];
                var orderDate = DateTime.UtcNow.Date.AddDays(-(statuses.Length - i) * 5 + random.Next(0, 3));

                var order = new Order
                {
                    ApplicationUserId = customer.Id,
                    OrderNumber = $"BM-{orderDate:yyyyMMdd}-{(i + 1):D4}",
                    CustomerName = customer.FullName,
                    PhoneNumber = customer.PhoneNumber,
                    ShippingAddress = customer.Address,
                    OrderDate = orderDate.AddHours(9 + random.Next(0, 8)),
                    Status = status,
                    PaymentMethod = i % 3 == 0 ? PaymentMethod.BankTransfer : PaymentMethod.CashOnDelivery,
                    PaymentStatus = status == OrderStatus.Delivered ? PaymentStatus.Paid
                        : status == OrderStatus.Cancelled ? PaymentStatus.Refunded
                        : PaymentStatus.Unpaid,
                    Notes = i % 4 == 0 ? "Please deliver before noon and call on arrival at the site gate." : null
                };

                var lineCount = random.Next(2, 5);
                var chosen = products.OrderBy(_ => random.Next()).Take(lineCount).ToList();
                var subtotal = 0m;

                foreach (var product in chosen)
                {
                    var quantity = product.Unit == ProductUnit.Piece
                        ? random.Next(5, 40)
                        : random.Next(1, 12);

                    var unitPrice = product.EffectivePrice;
                    var lineTotal = quantity * unitPrice;
                    subtotal += lineTotal;

                    order.OrderItems.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        Quantity = quantity,
                        UnitPrice = unitPrice,
                        TotalPrice = lineTotal
                    });
                }

                order.TotalAmount = subtotal + (subtotal >= 1000m ? 0m : 25m);
                orders.Add(order);
            }

            context.Orders.AddRange(orders);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // Sample reviews (approved and pending)
        // ------------------------------------------------------------------
        private static async Task SeedReviewsAsync(ApplicationDbContext context, List<ApplicationUser> customers)
        {
            if (await context.Reviews.AnyAsync() || !customers.Any())
            {
                return;
            }

            var comments = new[]
            {
                ("Excellent quality and the delivery arrived exactly on schedule. The cement performed consistently across the whole slab pour.", 5, true),
                ("Strong material and fair pricing. Packaging protected everything well during transport to the site.", 5, true),
                ("Good product overall. A few bags were slightly dusty but the quality itself was not affected.", 4, true),
                ("Exactly what our project specification required. We will order these quantities again next month.", 5, true),
                ("Solid performance on site and the finish looks professional. Recommended for residential work.", 4, true),
                ("Delivery took one day longer than expected, but the material quality made up for the delay.", 4, true),
                ("The tiles matched the sample perfectly and the anti-slip surface works well outdoors.", 5, true),
                ("Reliable tool with plenty of power. Battery life is good for a full working day.", 5, true),
                ("Decent value for the price although the finish could be a little more uniform.", 3, true),
                ("Waiting for the team to confirm long-term durability, but the first impression is very positive.", 4, false),
                ("Product arrived in good condition. I will update this review after the full installation.", 4, false)
            };

            var orderedProducts = await context.OrderItems
                .Include(oi => oi.Order)
                .Select(oi => new { oi.ProductId, oi.Order.ApplicationUserId, oi.Order.OrderDate })
                .Distinct()
                .ToListAsync();

            var reviews = new List<Review>();
            var index = 0;

            foreach (var entry in orderedProducts)
            {
                if (index >= comments.Length)
                {
                    break;
                }

                if (reviews.Any(r => r.ProductId == entry.ProductId && r.ApplicationUserId == entry.ApplicationUserId))
                {
                    continue;
                }

                var (comment, rating, approved) = comments[index];

                reviews.Add(new Review
                {
                    ProductId = entry.ProductId,
                    ApplicationUserId = entry.ApplicationUserId,
                    Rating = rating,
                    Comment = comment,
                    IsApproved = approved,
                    CreatedAt = entry.OrderDate.AddDays(4)
                });

                index++;
            }

            context.Reviews.AddRange(reviews);
            await context.SaveChangesAsync();
        }

        // ------------------------------------------------------------------
        // Sample wishlist entries
        // ------------------------------------------------------------------
        private static async Task SeedWishlistAsync(ApplicationDbContext context, List<ApplicationUser> customers)
        {
            if (await context.Wishlists.AnyAsync() || !customers.Any())
            {
                return;
            }

            var featured = await context.Products
                .Where(p => p.IsFeatured && p.IsActive)
                .OrderBy(p => p.Id)
                .Take(6)
                .Select(p => p.Id)
                .ToListAsync();

            if (!featured.Any())
            {
                return;
            }

            var entries = new List<Wishlist>();

            for (var i = 0; i < customers.Count; i++)
            {
                var customer = customers[i];

                for (var j = 0; j < 3; j++)
                {
                    var productId = featured[(i + j) % featured.Count];

                    if (entries.Any(e => e.ApplicationUserId == customer.Id && e.ProductId == productId))
                    {
                        continue;
                    }

                    entries.Add(new Wishlist
                    {
                        ApplicationUserId = customer.Id,
                        ProductId = productId,
                        CreatedAt = DateTime.UtcNow.AddDays(-(i * 4 + j))
                    });
                }
            }

            context.Wishlists.AddRange(entries);
            await context.SaveChangesAsync();
        }

    }
}
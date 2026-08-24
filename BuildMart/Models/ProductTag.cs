namespace BuildMart.Models
{
    /// <summary>
    /// Join entity implementing the Many-to-Many relationship Product M:N Tag.
    /// The composite primary key (ProductId, TagId) is configured with the Fluent API.
    /// </summary>
    public class ProductTag
    {
        /// <summary>Composite key part 1 / foreign key to Product.</summary>
        public int ProductId { get; set; }

        /// <summary>Composite key part 2 / foreign key to Tag.</summary>
        public int TagId { get; set; }

        public Product Product { get; set; }

        public Tag Tag { get; set; }
    }
}
namespace BuildMart.Data
{
    /// <summary>Central definition of the application roles used by [Authorize(Roles = ...)].</summary>
    public static class RoleConstants
    {
        public const string Admin = "Admin";
        public const string Customer = "Customer";

        public static readonly string[] All = { Admin, Customer };
    }
}
namespace BuildMart.Areas.Admin.Models
{
    /// <summary>Model for the reusable _DashboardCard partial view.</summary>
    public class DashboardCardModel
    {
        public string Label { get; set; }

        public string Value { get; set; }

        public string Icon { get; set; } = "bi-graph-up";

        /// <summary>One of: accent, success, warning, danger, navy.</summary>
        public string Variant { get; set; } = "navy";

        public string Note { get; set; }
    }
}
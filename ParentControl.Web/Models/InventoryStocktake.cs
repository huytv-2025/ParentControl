using System;

namespace ParentControl.Web.Models
{
    public class InventoryStocktake
    {
        public long Id { get; set; }

        public string DatabaseName { get; set; } = string.Empty;

        public string VPeriod { get; set; } = string.Empty;

        public string RVC { get; set; } = string.Empty;

        public string VICode { get; set; } = string.Empty;

        public decimal BookQuantity { get; set; }

        public decimal CountedQuantity { get; set; }

        public decimal Difference { get; private set; }

        public DateTime? LastScanAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public string? Status { get; set; }
    }
}
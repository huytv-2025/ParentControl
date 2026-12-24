using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParentControl.Web.Models
{
    [Table("AssetLiquidationScan")]
    public class AssetLiquidationScan
    {
        [Key]
        public long Id { get; set; }

        [Required]
        [MaxLength(128)]
        public string DatabaseName { get; set; } = "";

        [Required]
        [StringLength(6)]
        public string Period { get; set; } = "";

        [Required]
        [MaxLength(20)]
        public string ObjectType { get; set; } = "asset";

        [Required]
        [MaxLength(100)]
        public string DepartmentCode { get; set; } = "";

        [Required]
        [MaxLength(100)]
        public string AssetItemCode { get; set; } = "";

        [Column(TypeName = "decimal(18,2)")]
        public decimal ScannedQuantity { get; set; }

        public int ScanCount { get; set; }

        public DateTime? FirstScannedAt { get; set; }

        public DateTime? LastScannedAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }
    }
}
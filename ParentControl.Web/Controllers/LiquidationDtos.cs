namespace ParentControl.Web.Models.AssetQr
{
    /// <summary>
    /// Kết quả trả về của GET /api/liquidation/assets
    /// </summary>
    public class LiquidationListResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? ObjectType { get; set; }

        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        public decimal TotalGross { get; set; }
        public decimal TotalNet { get; set; }

        public List<LiquidationAssetItemDto> Items { get; set; } = new();
    }

    /// <summary>
    /// Một dòng AssetItem (JOIN Department)
    /// </summary>
    public class LiquidationAssetItemDto
    {
        public string AssetItemCode { get; set; } = "";
        public string? RemarkedName { get; set; }
        public string? SerialNumber { get; set; }

        public string? AssetClassCode { get; set; }
        public string? AssetClassName { get; set; }

        public string? DepartmentCode { get; set; }
        public string? DepartmentName { get; set; }

        public string? LocationCode { get; set; }
        public string? Status { get; set; }
        public string? AssetUser { get; set; }

        public decimal? Gross { get; set; }
        public decimal? Depreciate { get; set; }
        public decimal? NET { get; set; }
        public string? CurrCode { get; set; }
        public string? QrText { get; set; }
        public DateTime? PurchaseDate { get; set; }
        public DateTime? PostDate { get; set; }

        public string? Description { get; set; }
        public decimal? Quantity { get; set; }
        public decimal? SLVQty { get; set; }
        public string? Manufacturer { get; set; }
        public string? VoucherNo { get; set; }
        public string? InvoiceNo { get; set; }
        public string? AssetGroup { get; set; }
        public string? HotelID { get; set; }
    }

    /// <summary>
    /// Một bộ phận trong dropdown (GET /api/liquidation/departments)
    /// </summary>
    public class LiquidationDepartmentDto
    {
        public string DepartmentCode { get; set; } = "";
        public string? DepartmentName { get; set; }
        public int AssetCount { get; set; }
    }
}
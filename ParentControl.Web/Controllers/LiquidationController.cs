using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ParentControl.Web.Models.AssetQr;
using System.Text.RegularExpressions;
namespace ParentControl.Web.Controllers.Api
{
    /// <summary>
    /// API Thanh lý TSCĐ — lấy số liệu AssetItem JOIN Department.
    /// Dùng chung cách truyền ?database= như TestDatabase / LookupAsset hiện có.
    ///
    /// GET /api/liquidation/assets?database=&amp;departmentCode=&amp;search=&amp;page=&amp;pageSize=
    /// GET /api/liquidation/departments?database=
    /// GET /api/liquidation/summary?database=&amp;departmentCode=
    /// GET /api/liquidation/scan?database=&amp;departmentCode=&amp;assetItemCode=
    /// </summary>
    [ApiController]
    [Route("api/liquidation")]
    public class LiquidationController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<LiquidationController> _logger;

        public LiquidationController(
            IConfiguration configuration,
            ILogger<LiquidationController> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        /// <summary>
        /// Danh sách TSCĐ để thanh lý: AssetItem LEFT JOIN Department.
        /// Lọc theo mã bộ phận + tìm kiếm, có phân trang và tổng Gross/NET.
        /// </summary>
        /// 
        [HttpGet("assets")]
        public async Task<ActionResult<LiquidationListResponse>> GetAssets(
            [FromQuery] string database,
            [FromQuery] string? departmentCode = null,
            [FromQuery] string? period = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (!TryValidateDatabase(database, out var error))
            {
                return BadRequest(new LiquidationListResponse
                {
                    Success = false,
                    Message = error
                });
            }
            period = Normalize(period);

            if (period != null &&
                !Regex.IsMatch(period, @"^\d{6}$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Kỳ thanh lý không hợp lệ. Định dạng phải là YYYYMM, ví dụ 202610."
                });
            }
            page = page < 1 ? 1 : page;
            pageSize = pageSize < 1 ? 20 : Math.Min(pageSize, 1000);
            var offset = (page - 1) * pageSize;
            search = Normalize(search);
            departmentCode = Normalize(departmentCode);

            try
            {
                await using var conn = OpenSmile(database);
                await conn.OpenAsync(cancellationToken);

                // Tổng số + tổng tiền trên phạm vi lọc
                // (không dùng TRY_CONVERT vì DB compatibility level < 110 không hỗ trợ)
                const string sqlAgg = @"
SELECT
    COUNT(1) AS TotalCount,
    ISNULL(SUM(CASE WHEN ISNUMERIC(a.Gross) = 1
                    THEN CONVERT(decimal(18,2), a.Gross) ELSE 0 END), 0) AS TotalGross,
    ISNULL(SUM(CASE WHEN ISNUMERIC(a.NET) = 1
                    THEN CONVERT(decimal(18,2), a.NET) ELSE 0 END), 0) AS TotalNet
FROM dbo.AssetItem a
LEFT JOIN dbo.Department d
    ON a.DepartmentCode = d.DepartmentCode
WHERE
    (@DepartmentCode IS NULL OR a.DepartmentCode = @DepartmentCode)
    AND (
        @Search IS NULL
        OR a.AssetItemCode LIKE '%' + @Search + '%'
        OR ISNULL(a.RemarkedName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.SerialNumber, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.DepartmentCode, N'') LIKE '%' + @Search + '%'
        OR ISNULL(d.DepartmentName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.AssetClassName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.LocationCode, N'') LIKE '%' + @Search + '%'
    );";

                int totalCount;
                decimal totalGross;
                decimal totalNet;

                await using (var cmdAgg = new SqlCommand(sqlAgg, conn))
                {
                    AddFilters(cmdAgg, search, departmentCode);
                    await using var r = await cmdAgg.ExecuteReaderAsync(cancellationToken);
                    if (!await r.ReadAsync(cancellationToken))
                    {
                        totalCount = 0;
                        totalGross = 0;
                        totalNet = 0;
                    }
                    else
                    {
                        totalCount = Convert.ToInt32(r["TotalCount"]);
                        totalGross = Convert.ToDecimal(r["TotalGross"]);
                        totalNet = Convert.ToDecimal(r["TotalNet"]);
                    }
                }

                const string sqlList = @"
SELECT 
    a.AssetItemCode, 
    a.RemarkedName, 
    a.SerialNumber, 
    a.AssetClassCode, 
    a.AssetClassName, 
    a.DepartmentCode, 
    d.DepartmentName, 
    a.LocationCode, 
    a.Status, 
    a.AssetUser, 
    a.Gross, 
    a.Depreciate, 
    a.NET, 
    a.CurrCode, 
    a.PurchaseDate, 
    a.PostDate, 
    a.Description, 
    a.Quantity, 
    a.Manufacturer, 
    a.VoucherNo, 
    a.InvoiceNo, 
    a.AssetGroup, 
    a.HotelID,
    ISNULL(l.SLVQty, 0) AS SLVQty,
    q.QrText AS QrText          -- ← thêm cột QR
FROM dbo.AssetItem a
LEFT JOIN dbo.Department d
    ON a.DepartmentCode = d.DepartmentCode
LEFT JOIN dbo.LiquidationScan l
    ON l.AssetItemCode = a.AssetItemCode
    AND l.DepartmentCode = a.DepartmentCode
    AND (
        @Period IS NULL
        OR l.Period = @Period
    )
LEFT JOIN dbo.AssetQrCode q          -- ← JOIN bảng QR
    ON q.ObjectCode = a.AssetItemCode
   AND (q.ObjectType = 'asset' OR q.ObjectType IS NULL)
WHERE
    (
        @DepartmentCode IS NULL
        OR a.DepartmentCode = @DepartmentCode
    )
    AND (
        @Search IS NULL
        OR a.AssetItemCode LIKE '%' + @Search + '%'
        OR ISNULL(a.RemarkedName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.SerialNumber, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.DepartmentCode, N'') LIKE '%' + @Search + '%'
        OR ISNULL(d.DepartmentName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.AssetClassName, N'') LIKE '%' + @Search + '%'
        OR ISNULL(a.LocationCode, N'') LIKE '%' + @Search + '%'
    )
ORDER BY
    a.DepartmentCode,
    a.AssetItemCode
OFFSET @Offset ROWS
FETCH NEXT @PageSize ROWS ONLY;";

                var items = new List<LiquidationAssetItemDto>();
                await using (var cmd = new SqlCommand(sqlList, conn))
                {
                    AddFilters(cmd, search, departmentCode);

                    cmd.Parameters.Add(
                        "@Period",
                        SqlDbType.Char,
                        6
                    ).Value = (object?)period ?? DBNull.Value;

                    cmd.Parameters.AddWithValue("@Offset", offset);
                    cmd.Parameters.AddWithValue("@PageSize", pageSize);

                    await using var reader =
                        await cmd.ExecuteReaderAsync(cancellationToken);

                    while (await reader.ReadAsync(cancellationToken))
                    {
                        items.Add(MapAsset(reader));
                    }
                }
                var totalPages = pageSize == 0
                    ? 0
                    : (int)Math.Ceiling(totalCount / (double)pageSize);

                return Ok(new LiquidationListResponse
                {
                    Success = true,
                    ObjectType = "asset",
                    Page = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = totalPages,
                    TotalGross = totalGross,
                    TotalNet = totalNet,
                    Items = items
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex, "Liquidation assets SQL. DB={Database}", database);
                return StatusCode(500, new LiquidationListResponse
                {
                    Success = false,
                    Message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Liquidation assets. DB={Database}", database);
                return StatusCode(500, new LiquidationListResponse
                {
                    Success = false,
                    Message = "Không tải được danh sách TSCĐ: " + ex.Message
                });
            }
        }

        /// <summary>
        /// Danh sách bộ phận có TSCĐ (để lọc trên UI Thanh lý).
        /// </summary>
        [HttpGet("departments")]
        public async Task<IActionResult> GetDepartments(
            [FromQuery] string database,
            CancellationToken cancellationToken = default)
        {
            if (!TryValidateDatabase(database, out var error))
            {
                return BadRequest(new { success = false, message = error });
            }

            try
            {
                await using var conn = OpenSmile(database);
                await conn.OpenAsync(cancellationToken);

                const string sql = @"
SELECT
    ISNULL(a.DepartmentCode, N'') AS DepartmentCode,
    MAX(d.DepartmentName) AS DepartmentName,
    COUNT(1) AS AssetCount
FROM dbo.AssetItem a
LEFT JOIN dbo.Department d
    ON a.DepartmentCode = d.DepartmentCode
WHERE
    a.DepartmentCode IS NOT NULL
    AND LTRIM(RTRIM(a.DepartmentCode)) <> N''
GROUP BY a.DepartmentCode
ORDER BY a.DepartmentCode;";

                var items = new List<LiquidationDepartmentDto>();
                await using var cmd = new SqlCommand(sql, conn);
                await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    items.Add(new LiquidationDepartmentDto
                    {
                        DepartmentCode = reader["DepartmentCode"]?.ToString() ?? "",
                        DepartmentName = reader["DepartmentName"]?.ToString(),
                        AssetCount = Convert.ToInt32(reader["AssetCount"])
                    });
                }

                return Ok(new { success = true, items });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Liquidation departments. DB={Database}", database);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không tải được bộ phận: " + ex.Message
                });
            }
        }

        /// <summary>
        /// Tóm tắt nhanh theo bộ phận (số lượng, tổng nguyên giá, GTCL).
        /// </summary>
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(
            [FromQuery] string database,
            [FromQuery] string? departmentCode = null,
            CancellationToken cancellationToken = default)
        {
            if (!TryValidateDatabase(database, out var error))
            {
                return BadRequest(new { success = false, message = error });
            }

            departmentCode = Normalize(departmentCode);

            try
            {
                await using var conn = OpenSmile(database);
                await conn.OpenAsync(cancellationToken);

                const string sql = @"
SELECT
    COUNT(1) AS TotalCount,
    ISNULL(SUM(CASE WHEN ISNUMERIC(a.Gross) = 1
                    THEN CONVERT(decimal(18,2), a.Gross) ELSE 0 END), 0) AS TotalGross,
    ISNULL(SUM(CASE WHEN ISNUMERIC(a.Depreciate) = 1
                    THEN CONVERT(decimal(18,2), a.Depreciate) ELSE 0 END), 0) AS TotalDepreciate,
    ISNULL(SUM(CASE WHEN ISNUMERIC(a.NET) = 1
                    THEN CONVERT(decimal(18,2), a.NET) ELSE 0 END), 0) AS TotalNet
FROM dbo.AssetItem a
WHERE (@DepartmentCode IS NULL OR a.DepartmentCode = @DepartmentCode);";

                await using var cmd = new SqlCommand(sql, conn);
                cmd.Parameters.Add("@DepartmentCode", SqlDbType.NVarChar, 50).Value =
                    (object?)departmentCode ?? DBNull.Value;

                await using var r = await cmd.ExecuteReaderAsync(cancellationToken);
                if (!await r.ReadAsync(cancellationToken))
                {
                    return Ok(new
                    {
                        success = true,
                        totalCount = 0,
                        totalGross = 0m,
                        totalDepreciate = 0m,
                        totalNet = 0m
                    });
                }

                return Ok(new
                {
                    success = true,
                    totalCount = Convert.ToInt32(r["TotalCount"]),
                    totalGross = Convert.ToDecimal(r["TotalGross"]),
                    totalDepreciate = Convert.ToDecimal(r["TotalDepreciate"]),
                    totalNet = Convert.ToDecimal(r["TotalNet"])
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Liquidation summary. DB={Database}", database);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không tải được tóm tắt: " + ex.Message
                });
            }
        }

        /// <summary>
        /// Kiểm tra 1 lần quét: mã có trong AssetItem và có đúng bộ phận đang kiểm kê không.
        ///
        ///  success = true               : đúng bộ phận
        ///  code = "WRONG_DEPARTMENT"    : mã có nhưng thuộc bộ phận khác
        ///  code = "NOT_FOUND"           : không có mã này trong AssetItem
        /// </summary>
        [HttpGet("scan")]
        
        public async Task<IActionResult> ScanAsset(
    [FromQuery] string database,
    [FromQuery] string? departmentCode = null,
    [FromQuery] string? assetItemCode = null,
    [FromQuery] string? period = null,
    CancellationToken cancellationToken = default)
        {
            if (!TryValidateDatabase(database, out var error))
            {
                return BadRequest(new
                {
                    success = false,
                    code = "BAD_DATABASE",
                    message = error
                });
            }

            database = database.Trim();
            departmentCode = Normalize(departmentCode);
            assetItemCode = Normalize(assetItemCode);
            period = Normalize(period);

            if (departmentCode == null)
            {
                return BadRequest(new
                {
                    success = false,
                    code = "MISSING_DEPARTMENT",
                    message = "Chưa chọn bộ phận."
                });
            }

            if (assetItemCode == null)
            {
                return BadRequest(new
                {
                    success = false,
                    code = "MISSING_CODE",
                    message = "Thiếu mã tài sản."
                });
            }

            if (period == null)
            {
                return BadRequest(new
                {
                    success = false,
                    code = "MISSING_PERIOD",
                    message = "Chưa nhập kỳ thanh lý."
                });
            }

            if (!Regex.IsMatch(period, @"^\d{6}$"))
            {
                return BadRequest(new
                {
                    success = false,
                    code = "BAD_PERIOD",
                    message = "Kỳ thanh lý phải có dạng YYYYMM, ví dụ 202610."
                });
            }

            try
            {
                await using var conn = OpenSmile(database);
                await conn.OpenAsync(cancellationToken);

                // ============================================================
                // 1. KIỂM TRA TÀI SẢN
                // ============================================================

                const string sqlAsset = @"
SELECT TOP 1
    a.AssetItemCode,
    a.RemarkedName,
    a.SerialNumber,
    a.AssetClassCode,
    a.AssetClassName,
    a.DepartmentCode,
    d.DepartmentName,
    a.LocationCode,
    a.Status,
    a.AssetUser,
    a.Gross,
    a.Depreciate,
    a.NET,
    a.CurrCode,
    a.PurchaseDate,
    a.PostDate,
    a.Description,
    a.Quantity,
    a.Manufacturer,
    a.VoucherNo,
    a.InvoiceNo,
    a.AssetGroup,
    a.HotelID
FROM dbo.AssetItem a
LEFT JOIN dbo.Department d
    ON a.DepartmentCode = d.DepartmentCode
WHERE a.AssetItemCode = @AssetItemCode
ORDER BY a.AssetItemCode;";

                await using var cmdAsset = new SqlCommand(sqlAsset, conn);

                cmdAsset.Parameters.Add(
                    "@AssetItemCode",
                    SqlDbType.NVarChar,
                    100
                ).Value = assetItemCode;

                await using var reader =
                    await cmdAsset.ExecuteReaderAsync(cancellationToken);

                if (!await reader.ReadAsync(cancellationToken))
                {
                    return NotFound(new
                    {
                        success = false,
                        code = "NOT_FOUND",
                        message = "Không tìm thấy tài sản \"" +
                                  assetItemCode +
                                  "\"."
                    });
                }

                var item = MapAsset(reader);

                var sameDepartment = string.Equals(
                    (item.DepartmentCode ?? "").Trim(),
                    departmentCode,
                    StringComparison.OrdinalIgnoreCase);

                if (!sameDepartment)
                {
                    return Ok(new
                    {
                        success = false,
                        code = "WRONG_DEPARTMENT",
                        message =
                            "Tài sản " + assetItemCode +
                            " thuộc bộ phận " +
                            (string.IsNullOrWhiteSpace(item.DepartmentCode)
                                ? "(trống)"
                                : item.DepartmentCode) +
                            ", không thuộc bộ phận " +
                            departmentCode + ".",
                        item
                    });
                }

                await reader.CloseAsync();

                // ============================================================
                // 2. GHI VÀO LIQUIDATIONSCAN THEO ĐÚNG KỲ
                // ============================================================

                const string sqlUpsert = @"
IF EXISTS
(
    SELECT 1
    FROM dbo.LiquidationScan
    WHERE AssetItemCode = @AssetItemCode
      AND DepartmentCode = @DepartmentCode
      AND Period = @Period
)
BEGIN

    UPDATE dbo.LiquidationScan
    SET
        SLVQty = ISNULL(SLVQty, 0) + 1,
        LastScanAt = GETDATE()
    WHERE AssetItemCode = @AssetItemCode
      AND DepartmentCode = @DepartmentCode
      AND Period = @Period;

END
ELSE
BEGIN

    INSERT INTO dbo.LiquidationScan
    (
        AssetItemCode,
        DepartmentCode,
        Period,
        SLVQty,
        LastScanAt
    )
    VALUES
    (
        @AssetItemCode,
        @DepartmentCode,
        @Period,
        1,
        GETDATE()
    );

END

SELECT
    SLVQty,
    LastScanAt
FROM dbo.LiquidationScan
WHERE AssetItemCode = @AssetItemCode
  AND DepartmentCode = @DepartmentCode
  AND Period = @Period;";

                await using var cmdUpsert =
                    new SqlCommand(sqlUpsert, conn);

                cmdUpsert.Parameters.Add(
                    "@AssetItemCode",
                    SqlDbType.NVarChar,
                    100
                ).Value = assetItemCode;

                cmdUpsert.Parameters.Add(
                    "@DepartmentCode",
                    SqlDbType.NVarChar,
                    50
                ).Value = departmentCode;

                cmdUpsert.Parameters.Add(
                    "@Period",
                    SqlDbType.Char,
                    6
                ).Value = period;

                decimal slvQty = 0;
                DateTime? lastScanAt = null;

                await using var result =
                    await cmdUpsert.ExecuteReaderAsync(cancellationToken);

                if (await result.ReadAsync(cancellationToken))
                {
                    if (!result.IsDBNull(
                            result.GetOrdinal("SLVQty")))
                    {
                        slvQty =
                            Convert.ToDecimal(
                                result["SLVQty"]);
                    }

                    if (!result.IsDBNull(
                            result.GetOrdinal("LastScanAt")))
                    {
                        lastScanAt =
                            Convert.ToDateTime(
                                result["LastScanAt"]);
                    }
                }

                return Ok(new
                {
                    success = true,
                    code = "OK",
                    message = "Đã ghi nhận quét vào kỳ " + period + ".",
                    period = period,
                    item = new
                    {
                        item.AssetItemCode,
                        item.RemarkedName,
                        item.SerialNumber,
                        item.AssetClassCode,
                        item.AssetClassName,
                        item.DepartmentCode,
                        item.DepartmentName,
                        item.LocationCode,
                        item.Status,
                        item.AssetUser,
                        item.Gross,
                        item.Depreciate,
                        item.NET,
                        item.CurrCode,
                        item.PurchaseDate,
                        item.PostDate,
                        item.Description,
                        item.Quantity,
                        item.Manufacturer,
                        item.VoucherNo,
                        item.InvoiceNo,
                        item.AssetGroup,
                        item.HotelID,

                        SLVQty = slvQty,
                        LastScanAt = lastScanAt
                    }
                });
            }
            catch (SqlException ex)
            {
                _logger.LogError(
                    ex,
                    "Liquidation scan SQL. DB={Database} Dept={Dept} Code={Code} Period={Period}",
                    database,
                    departmentCode,
                    assetItemCode,
                    period);

                return StatusCode(500, new
                {
                    success = false,
                    code = "SQL_ERROR",
                    message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Liquidation scan. DB={Database} Dept={Dept} Code={Code} Period={Period}",
                    database,
                    departmentCode,
                    assetItemCode,
                    period);

                return StatusCode(500, new
                {
                    success = false,
                    code = "ERROR",
                    message = "Không ghi nhận được mã quét: " +
                              ex.Message
                });
            }
        }

        // =====================================================================
        // Kết nối — ưu tiên dùng cùng cách với hệ thống cũ
        // =====================================================================

        /// <summary>
        /// Mở connection tới database SMILE.
        /// 1) SmileConnectionTemplate với {0} = tên DB
        /// 2) ConnectionStrings:DefaultConnection / Smile rồi đổi InitialCatalog
        ///
        /// Nếu project đã có helper (vd. SmileDb.Open(database)),
        /// thay thân hàm này gọi helper đó.
        /// </summary>
        private SqlConnection OpenSmile(string database)
        {
            var template = _configuration["SmileConnectionTemplate"]
                ?? _configuration.GetConnectionString("SmileTemplate");

            if (!string.IsNullOrWhiteSpace(template) && template.Contains("{0}"))
            {
                return new SqlConnection(string.Format(template, database));
            }

            var baseCs = _configuration.GetConnectionString("DefaultConnection")
                ?? _configuration.GetConnectionString("Smile")
                ?? _configuration.GetConnectionString("ParentControl");

            if (string.IsNullOrWhiteSpace(baseCs))
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình connection. Dùng SmileConnectionTemplate hoặc ConnectionStrings:DefaultConnection.");
            }

            var builder = new SqlConnectionStringBuilder(baseCs)
            {
                InitialCatalog = database
            };
            return new SqlConnection(builder.ConnectionString);
        }

        private static bool TryValidateDatabase(string? database, out string error)
        {
            error = "";
            if (string.IsNullOrWhiteSpace(database))
            {
                error = "Thiếu tên database. Hãy chọn Data SMILE trước.";
                return false;
            }

            foreach (var ch in database)
            {
                if (!(char.IsLetterOrDigit(ch) || ch == '_'))
                {
                    error = "Tên database không hợp lệ.";
                    return false;
                }
            }

            if (database.Length > 128)
            {
                error = "Tên database quá dài.";
                return false;
            }

            return true;
        }

        private static string? Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return value.Trim();
        }

        private static void AddFilters(SqlCommand cmd, string? search, string? departmentCode)
        {
            cmd.Parameters.Add("@Search", SqlDbType.NVarChar, 200).Value =
                (object?)search ?? DBNull.Value;
            cmd.Parameters.Add("@DepartmentCode", SqlDbType.NVarChar, 50).Value =
                (object?)departmentCode ?? DBNull.Value;
        }

        private static LiquidationAssetItemDto MapAsset(SqlDataReader r)
        {
            return new LiquidationAssetItemDto
            {
                AssetItemCode = S(r, "AssetItemCode") ?? "",
                RemarkedName = S(r, "RemarkedName"),
                SerialNumber = S(r, "SerialNumber"),
                AssetClassCode = S(r, "AssetClassCode"),
                AssetClassName = S(r, "AssetClassName"),
                DepartmentCode = S(r, "DepartmentCode"),
                DepartmentName = S(r, "DepartmentName"),
                LocationCode = S(r, "LocationCode"),
                Status = S(r, "Status"),
                AssetUser = S(r, "AssetUser"),

                Gross = D(r, "Gross"),
                Depreciate = D(r, "Depreciate"),
                NET = D(r, "NET"),

                CurrCode = S(r, "CurrCode"),
                QrText = S(r, "QrText"),
                PurchaseDate = Dt(r, "PurchaseDate"),
                PostDate = Dt(r, "PostDate"),

                Description = S(r, "Description"),
                Quantity = D(r, "Quantity"),

                // SLV của đúng kỳ đang chọn
                SLVQty = D(r, "SLVQty"),

                Manufacturer = S(r, "Manufacturer"),
                VoucherNo = S(r, "VoucherNo"),
                InvoiceNo = S(r, "InvoiceNo"),
                AssetGroup = S(r, "AssetGroup"),
                HotelID = S(r, "HotelID")
            };
        }

        private static string? S(SqlDataReader r, string col)
        {
            try
            {
                var i = r.GetOrdinal(col);
                return r.IsDBNull(i) ? null : r.GetValue(i)?.ToString();
            }
            catch { return null; }
        }

        private static decimal? D(SqlDataReader r, string col)
        {
            try
            {
                var i = r.GetOrdinal(col);
                if (r.IsDBNull(i)) return null;
                return Convert.ToDecimal(r.GetValue(i));
            }
            catch { return null; }
        }

        private static DateTime? Dt(SqlDataReader r, string col)
        {
            try
            {
                var i = r.GetOrdinal(col);
                if (r.IsDBNull(i)) return null;
                return Convert.ToDateTime(r.GetValue(i));
            }
            catch { return null; }
        }
    }
}
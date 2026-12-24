using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;

namespace ParentControl.Web.Controllers
{
    [ApiController]
    [Route("api/inventory")]
    public class InventoryController : ControllerBase
    {
        private static bool IsValidDatabaseName(string database)
        {
            return !string.IsNullOrWhiteSpace(database)
                   && Regex.IsMatch(database, @"^[A-Za-z0-9_]+$");
        }

        private static string BuildSmileConnectionString(string database)
        {
            if (!IsValidDatabaseName(database))
                throw new ArgumentException("Tên database không hợp lệ.");

            return
                $"Server=localhost;" +
                $"Database={database};" +
                $"Trusted_Connection=True;" +
                $"TrustServerCertificate=True;";
        }

        // ============================================================
        // 1. LẤY DANH SÁCH KỲ
        // GET /api/inventory/periods?database=SMILE_BO_FSNT
        // ============================================================
        [HttpGet("periods")]
        public async Task<IActionResult> GetPeriods([FromQuery] string database)
        {
            try
            {
                if (!IsValidDatabaseName(database))
                {
                    return BadRequest(new { success = false, message = "Database không hợp lệ." });
                }

                var result = new List<string>();
                var connectionString = BuildSmileConnectionString(database);

                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT DISTINCT VPeriod
                    FROM Inventory
                    WHERE VPeriod IS NOT NULL
                      AND LTRIM(RTRIM(CONVERT(nvarchar(20), VPeriod))) <> ''
                    ORDER BY VPeriod DESC;";

                await using var command = new SqlCommand(sql, connection);
                await using var reader = await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    var period = reader["VPeriod"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(period))
                        result.Add(period);
                }

                return Ok(new
                {
                    success = true,
                    database,
                    periods = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ============================================================
        // 2. LẤY DANH SÁCH KHO
        // GET /api/inventory/warehouses?database=...&period=202608
        // ============================================================
        [HttpGet("warehouses")]
        public async Task<IActionResult> GetWarehouses(
            [FromQuery] string database,
            [FromQuery] string period)
        {
            try
            {
                if (!IsValidDatabaseName(database))
                    return BadRequest(new { success = false, message = "Database không hợp lệ." });

                if (string.IsNullOrWhiteSpace(period))
                    return BadRequest(new { success = false, message = "Chưa chọn kỳ." });

                var result = new List<string>();
                var connectionString = BuildSmileConnectionString(database);

                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                const string sql = @"
                    SELECT DISTINCT RVC
                    FROM Inventory
                    WHERE VPeriod = @period
                      AND RVC IS NOT NULL
                      AND LTRIM(RTRIM(CONVERT(nvarchar(100), RVC))) <> ''
                    ORDER BY RVC;";

                await using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@period", period);

                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var rvc = reader["RVC"]?.ToString();
                    if (!string.IsNullOrWhiteSpace(rvc))
                        result.Add(rvc);
                }

                return Ok(new
                {
                    success = true,
                    database,
                    period,
                    warehouses = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        // ============================================================
        // 3. LẤY DANH SÁCH HÀNG HÓA
        // GET /api/inventory/items?database=...&period=202608&rvc=250&search=...
        // ============================================================
        [HttpGet("items")]
        public async Task<IActionResult> GetItems(
            [FromQuery] string database,
            [FromQuery] string period,
            [FromQuery] string rvc,
            [FromQuery] string? search = null)
        {
            try
            {
                if (!IsValidDatabaseName(database))
                    return BadRequest(new { success = false, message = "Database không hợp lệ." });

                if (string.IsNullOrWhiteSpace(period))
                    return BadRequest(new { success = false, message = "Chưa chọn kỳ." });

                if (string.IsNullOrWhiteSpace(rvc))
                    return BadRequest(new { success = false, message = "Chưa chọn kho." });

                var result = new List<InventoryItemDto>();
                var connectionString = BuildSmileConnectionString(database);

                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                // Lưu ý: ItemDef có thể không có cột tên hàng.
                // Nếu sau này có cột IName / ItemName / Description thì thêm vào SELECT.
                const string sql = @"
                    SELECT
                        i.VPeriod,
                        i.RVC,
                        i.VICode,
                        i.VEnd,
                        d.IUnit,
                        f.UnitCode,
                        f.UnitName
                    FROM Inventory i
                    LEFT JOIN ItemDef d ON d.ICode = i.VICode
                    LEFT JOIN IUnitDef f ON f.UnitCode = d.IUnit
                    WHERE i.VPeriod = @period
                      AND i.RVC = @rvc
                      AND (
                            @search IS NULL
                            OR @search = ''
                            OR i.VICode LIKE '%' + @search + '%'
                          )
                    ORDER BY i.VICode;";

                await using var command = new SqlCommand(sql, connection);
                command.Parameters.AddWithValue("@period", period);
                command.Parameters.AddWithValue("@rvc", rvc);
                command.Parameters.AddWithValue("@search", (object?)search ?? DBNull.Value);

                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    result.Add(new InventoryItemDto
                    {
                        Period = reader["VPeriod"]?.ToString() ?? "",
                        Warehouse = reader["RVC"]?.ToString() ?? "",
                        ItemCode = reader["VICode"]?.ToString() ?? "",
                        BookQuantity = reader["VEnd"] == DBNull.Value
                            ? 0
                            : Convert.ToDecimal(reader["VEnd"]),
                        UnitCode = reader["UnitCode"]?.ToString() ?? "",
                        UnitName = reader["UnitName"]?.ToString() ?? "",
                        ItemName = "" // chưa có cột tên
                    });
                }

                return Ok(new
                {
                    success = true,
                    database,
                    period,
                    warehouse = rvc,
                    total = result.Count,
                    items = result
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }

    public class InventoryItemDto
    {
        public string Period { get; set; } = "";
        public string Warehouse { get; set; } = "";
        public string ItemCode { get; set; } = "";
        public string ItemName { get; set; } = "";
        public decimal BookQuantity { get; set; }
        public string UnitCode { get; set; } = "";
        public string UnitName { get; set; } = "";
    }
}
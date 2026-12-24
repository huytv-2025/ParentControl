using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using ParentControl.Web.Hubs;
using System.Data;
using System.Text.RegularExpressions;

namespace ParentControl.Web.Controllers
{
    public class AssetQrController : Controller
    {
        private readonly IConfiguration _configuration;

        public AssetQrController(
            IConfiguration configuration)
        {
            _configuration = configuration;
        }


        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
        [HttpGet]
        public IActionResult Scan(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return BadRequest(
                    "Thiếu SessionId."
                );
            }

            ViewBag.SessionId =
                sessionId.Trim();

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> TestDatabase(
            string database)
        {
            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa nhập tên Data."
                });
            }


            database =
                database.Trim();


            /*
             * Không cho phép ký tự SQL đặc biệt.
             *
             * Ví dụ hợp lệ:
             *
             * SMILE_BO
             * SMILE_BO_VPCT
             * SMILE_BO_FSNT
             */

            if (!Regex.IsMatch(
                    database,
                    @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message =
                        "Tên Data không hợp lệ. " +
                        "Chỉ được dùng chữ, số và dấu _."
                });
            }


            var server =
                _configuration[
                    "SmileServer"
                ];


            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message =
                            "Chưa cấu hình SmileServer " +
                            "trong appsettings.json."
                    });
            }


            /*
             * Chưa đụng DefaultConnection
             * của ParentControl.
             *
             * Đây là connection riêng cho SMILE.
             */

            var connectionString =
                "Server=" +
                server +
                ";" +
                "Database=" +
                database +
                ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=5;";


            try
            {
                await using var connection =
                    new SqlConnection(
                        connectionString
                    );


                await connection.OpenAsync();


                return Ok(new
                {
                    success = true,
                    database = database,
                    message =
                        "Kết nối Data thành công: " +
                        database
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    success = false,
                    database = database,
                    message =
                        "Không kết nối được Data \"" +
                        database +
                        "\". " +
                        ex.Message
                });
            }
        }
        [HttpGet]
        public async Task<IActionResult> LookupAsset(
    string database,
    string assetItemCode)
        {
            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa chọn Data SMILE."
                });
            }

            if (string.IsNullOrWhiteSpace(assetItemCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa nhập AssetItemCode."
                });
            }

            database = database.Trim();
            assetItemCode = assetItemCode.Trim();

            /*
             * Chỉ cho phép tên Database dạng:
             *
             * SMILE_BO
             * SMILE_BO_VPCT
             * SMILE_BO_FSNT
             */
            if (!Regex.IsMatch(
                    database,
                    @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Tên Data không hợp lệ."
                });
            }

            var server =
                _configuration["SmileServer"];

            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message =
                        "Chưa cấu hình SmileServer."
                });
            }

            /*
             * Kiểm tra AssetItemCode.
             *
             * Ví dụ:
             * 60110059-1
             * 60110059-2
             * 60110059-3
             */
            if (!Regex.IsMatch(
                    assetItemCode,
                    @"^[A-Za-z0-9_]+-[0-9]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message =
                        "AssetItemCode không đúng định dạng."
                });
            }

            var connectionString =
                "Server=" +
                server +
                ";" +
                "Database=" +
                database +
                ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=5;";

            try
            {
                await using var connection =
                    new SqlConnection(
                        connectionString);

                await connection.OpenAsync();

                /*
                 * =====================================================
                 * 1. LẤY THÔNG TIN ASSETITEM
                 * =====================================================
                 *
                 * Chỉ lấy dữ liệu.
                 *
                 * Không UPDATE.
                 * Không INSERT.
                 * Không DELETE.
                 */

                const string assetSql = @"
SELECT TOP 1
       AssetItemCode,
       VoucherNo,
       InvoiceNo,
       AssetClassCode,
       AssetClassName,
       AssetItemRefCode,
       AssetClassRefCode,
       AssetItemNumber,
       RemarkedName,
       DepartmentCode,
       LocationCode,
       StartPeriod,
       EndPeriod,
       SupplierCode,
       ProductionYear,
       ProductionCountry,
       Manufacturer,
       Origin,
       IsLocal,
       SerialNumber,
       Sparepart,
       Gross,
       Depreciate,
       NET,
       Final,
       CurrCode,
       Percentage,
       PurchasePeriod,
       PurchaseDate,
       PostDate,
       CreationDate,
       AssetUser,
       DprMethod,
       DprTableCode,
       DprByClass,
       CrAccount,
       DbAccount,
       Status,
       Description,
       Dimension,
       Weight,
       Capacity,
       AssetStatus,
       SalvageMark,
       PhisDept,
       PhisLoc,
       PhisUser,
       PhisStatus,
       InUsed,
       Quantity,
       AssetGroup,
       SlvgQty,
       FixedA,
       FixedP,
       AssetAccount,
       FirstPeriodA,
       StartDay,
       HotelID
FROM AssetItem
WHERE AssetItemCode = @AssetItemCode;
";

                await using var assetCommand =
                    new SqlCommand(
                        assetSql,
                        connection);

                assetCommand.Parameters.AddWithValue(
                    "@AssetItemCode",
                    assetItemCode);

                await using var reader =
                    await assetCommand.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            "Không tìm thấy AssetItemCode: " +
                            assetItemCode
                    });
                }

                /*
                 * Đọc AssetItem thành Dictionary.
                 *
                 * Cách này giúp bước đầu không phải
                 * tạo Model EF mới và không ảnh hưởng
                 * DbContext hiện tại.
                 */

                var asset =
                    new Dictionary<string, object?>(
                        StringComparer.OrdinalIgnoreCase);

                for (int i = 0;
                     i < reader.FieldCount;
                     i++)
                {
                    var value =
                        reader.IsDBNull(i)
                            ? null
                            : reader.GetValue(i);

                    asset[
                        reader.GetName(i)
                    ] = value;
                }

                await reader.CloseAsync();


                /*
                 * =====================================================
                 * 2. LẤY PHÂN BỔ / KHẤU HAO
                 * =====================================================
                 *
                 * AssetDeptPost có AssetItemCode.
                 */

                const string deptSql = @"
SELECT
       AssetItemCode,
       GLPeriod,
       Amount,
       DebitAccount,
       CreditAccount,
       Posted,
       DeptCode,
       JVNo,
       TrnType,
       trnQty,
       pDate,
       pUser,
       pDesc,
       PostType,
       TrnSeq,
       HotelID
FROM AssetDeprPost
WHERE AssetItemCode = @AssetItemCode
ORDER BY GLPeriod, TrnSeq;
";

                await using var deptCommand =
                    new SqlCommand(
                        deptSql,
                        connection);

                deptCommand.Parameters.AddWithValue(
                    "@AssetItemCode",
                    assetItemCode);

                await using var deptReader =
                    await deptCommand.ExecuteReaderAsync();

                var depreciation =
                    new List<Dictionary<string, object?>>();

                while (
                    await deptReader.ReadAsync())
                {
                    var row =
                        new Dictionary<string, object?>(
                            StringComparer.OrdinalIgnoreCase);

                    for (int i = 0;
                         i < deptReader.FieldCount;
                         i++)
                    {
                        var value =
                            deptReader.IsDBNull(i)
                                ? null
                                : deptReader.GetValue(i);

                        row[
                            deptReader.GetName(i)
                        ] = value;
                    }

                    depreciation.Add(row);
                }


                return Ok(new
                {
                    success = true,

                    database = database,

                    assetItemCode = assetItemCode,

                    asset = asset,

                    depreciation = depreciation,

                    depreciationCount =
                        depreciation.Count
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message =
                            "Lỗi SQL: " +
                            ex.Message
                    });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message =
                            "Lỗi: " +
                            ex.Message
                    });
            }
        }
        [HttpPost]
        [Route("/api/assetqr/scan-result")]
        public async Task<IActionResult> ScanResult(
    [FromServices] IHubContext<NotificationHub> hubContext,
    [FromBody] ScanResultRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu gửi lên không hợp lệ."
                });
            }

            if (string.IsNullOrWhiteSpace(request.SessionId))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Thiếu SessionId."
                });
            }

            if (string.IsNullOrWhiteSpace(request.AssetItemCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Thiếu AssetItemCode."
                });
            }

            var sessionId = request.SessionId.Trim();
            var assetItemCode = request.AssetItemCode.Trim();

            if (!Regex.IsMatch(
                    assetItemCode,
                    @"^[A-Za-z0-9_]+-[0-9]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "AssetItemCode không đúng định dạng."
                });
            }

            await hubContext
                .Clients
                .Group("AssetQr:" + sessionId)
                .SendAsync(
                    "AssetQrResultReceived",
                    new
                    {
                        sessionId = sessionId,
                        assetItemCode = assetItemCode
                    });

            return Ok(new
            {
                success = true,
                sessionId = sessionId,
                assetItemCode = assetItemCode,
                message = "Đã gửi AssetItemCode về máy tính."
            });
        }
        [HttpGet]
        [Route("/api/assetqr/list")]
        public async Task<IActionResult> ListAssets(
    string database,
    string search = "",
    int page = 1,
    int pageSize = 20)
        {
            // =====================================================
            // 1. KIỂM TRA DATABASE SMILE
            // =====================================================

            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa chọn Data SMILE."
                });
            }

            database = database.Trim();
            search = (search ?? "").Trim();
            if (!Regex.IsMatch(
                database,
                @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Tên Data không hợp lệ."
                });
            }


            // =====================================================
            // 2. LẤY SERVER SMILE
            // =====================================================

            var server =
                _configuration["SmileServer"];

            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Chưa cấu hình SmileServer."
                });
            }


            // =====================================================
            // 3. XỬ LÝ PHÂN TRANG
            // =====================================================

            if (page < 1)
            {
                page = 1;
            }

            // Mặc định 20 dòng/trang
            if (pageSize < 1)
            {
                pageSize = 20;
            }

            // Không cho phép lấy quá nhiều
            if (pageSize > 100)
            {
                pageSize = 100;
            }


            // =====================================================
            // 4. KẾT NỐI ĐÚNG DATA SMILE ĐÃ CHỌN
            // =====================================================

            var connectionString =
                "Server=" +
                server +
                ";" +
                "Database=" +
                database +
                ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=10;";


            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();


                // =================================================
                // 5. ĐẾM TỔNG SỐ ĐỐI TƯỢNG
                // =================================================

                const string countSql = @"
SELECT COUNT(*)
FROM AssetItem
WHERE ISNULL(AssetItemCode, '') <> ''
  AND
  (
      @Search = ''
      OR ISNULL(AssetItemCode, '') LIKE '%' + @Search + '%'
      OR ISNULL(RemarkedName, '') LIKE '%' + @Search + '%'
      OR ISNULL(SerialNumber, '') LIKE '%' + @Search + '%'
      OR ISNULL(AssetClassCode, '') LIKE '%' + @Search + '%'
      OR ISNULL(AssetClassName, '') LIKE '%' + @Search + '%'
  );
";

                int totalCount;

                await using (
    var countCommand =
        new SqlCommand(
            countSql,
            connection))
                {
                    countCommand.Parameters.Add(
                        new SqlParameter(
                            "@Search",
                            SqlDbType.NVarChar,
                            255)
                        {
                            Value = search
                        });

                    totalCount =
                        Convert.ToInt32(
                            await countCommand
                                .ExecuteScalarAsync());
                }

                // =================================================
                // 6. TÍNH TỔNG SỐ TRANG
                // =================================================

                int totalPages;

                if (totalCount == 0)
                {
                    totalPages = 0;
                }
                else
                {
                    totalPages =
                        (int)Math.Ceiling(
                            (double)totalCount /
                            pageSize);
                }


                // Nếu người dùng truyền page quá lớn
                if (totalPages > 0 &&
                    page > totalPages)
                {
                    page = totalPages;
                }


                // =================================================
                // 7. TÍNH OFFSET
                // =================================================

                int offset =
                    (page - 1) *
                    pageSize;


                // =================================================
                // 8. LẤY 20 ĐỐI TƯỢNG CỦA TRANG HIỆN TẠI
                //
                // AssetItem + AssetQrCode
                // ĐỀU TRONG DATABASE SMILE ĐANG CHỌN
                // =================================================

                const string sql = @"
SELECT
    a.AssetItemCode,
    a.RemarkedName,
    a.SerialNumber,
    a.AssetClassCode,
    a.AssetClassName,
    a.DepartmentCode,
    a.LocationCode,
    a.AssetStatus,
    a.InUsed,

    q.Id AS QrId,
    q.ObjectType AS QrObjectType,
    q.ObjectCode AS QrObjectCode,
    q.ObjectName AS QrObjectName,
    q.QrText,
    q.CreatedAt AS QrCreatedAt,
    q.UpdatedAt AS QrUpdatedAt

FROM AssetItem a

OUTER APPLY
(
    SELECT TOP 1
        Id,
        ObjectType,
        ObjectCode,
        ObjectName,
        QrText,
        CreatedAt,
        UpdatedAt
    FROM dbo.AssetQrCode
    WHERE ObjectType = 'asset'
      AND LTRIM(RTRIM(ObjectCode))
          = LTRIM(RTRIM(a.AssetItemCode))
    ORDER BY
        UpdatedAt DESC,
        CreatedAt DESC,
        Id DESC
) q

WHERE ISNULL(a.AssetItemCode, '') <> ''
  AND
  (
      @Search = ''
      OR ISNULL(a.AssetItemCode, '') LIKE '%' + @Search + '%'
      OR ISNULL(a.RemarkedName, '') LIKE '%' + @Search + '%'
      OR ISNULL(a.SerialNumber, '') LIKE '%' + @Search + '%'
      OR ISNULL(a.AssetClassCode, '') LIKE '%' + @Search + '%'
      OR ISNULL(a.AssetClassName, '') LIKE '%' + @Search + '%'
  )

ORDER BY a.AssetItemCode

OFFSET @Offset ROWS
FETCH NEXT @PageSize ROWS ONLY;
";


                await using var command =
                    new SqlCommand(
                        sql,
                        connection);


                command.Parameters.Add(
                    new SqlParameter(
                        "@Offset",
                        SqlDbType.Int)
                    {
                        Value = offset
                    });

                command.Parameters.Add(
                    new SqlParameter(
                        "@PageSize",
                        SqlDbType.Int)
                    {
                        Value = pageSize
                    });
                command.Parameters.Add(
    new SqlParameter(
        "@Search",
        SqlDbType.NVarChar,
        255)
    {
        Value = search
    });

                // =================================================
                // 9. ĐỌC DỮ LIỆU
                // =================================================

                await using var reader =
                    await command.ExecuteReaderAsync();


                var items =
                    new List<object>();


                int qrCount = 0;


                while (await reader.ReadAsync())
                {
                    var objectCode =
                        reader["AssetItemCode"]?
                            .ToString()?
                            .Trim();


                    if (string.IsNullOrWhiteSpace(
                        objectCode))
                    {
                        continue;
                    }


                    // =============================================
                    // QR
                    // =============================================

                    var qrText =
                        reader["QrText"]?
                            .ToString()?
                            .Trim();


                    bool hasQr =
                        !string.IsNullOrWhiteSpace(
                            qrText);


                    if (hasQr)
                    {
                        qrCount++;
                    }


                    // =============================================
                    // THÊM ĐỐI TƯỢNG
                    // =============================================

                    items.Add(new
                    {
                        objectType = "asset",

                        objectCode = objectCode,

                        objectName =
                            reader["RemarkedName"]?
                                .ToString(),

                        serialNumber =
                            reader["SerialNumber"]?
                                .ToString(),

                        assetClassCode =
                            reader["AssetClassCode"]?
                                .ToString(),

                        assetClassName =
                            reader["AssetClassName"]?
                                .ToString(),

                        departmentCode =
                            reader["DepartmentCode"]?
                                .ToString(),

                        locationCode =
                            reader["LocationCode"]?
                                .ToString(),

                        assetStatus =
                            reader["AssetStatus"]?
                                .ToString(),

                        inUsed =
                            reader["InUsed"]?
                                .ToString(),


                        // =========================================
                        // THÔNG TIN QR
                        // =========================================

                        qrId =
                            reader["QrId"] ==
                            DBNull.Value
                                ? null
                                : reader["QrId"],

                        qrText =
                            qrText ?? "",

                        hasQr =
                            hasQr,

                        qrObjectCode =
                            reader["QrObjectCode"]?
                                .ToString(),

                        qrObjectName =
                            reader["QrObjectName"]?
                                .ToString(),

                        qrCreatedAt =
                            reader["QrCreatedAt"] ==
                            DBNull.Value
                                ? null
                                : reader["QrCreatedAt"],

                        qrUpdatedAt =
                            reader["QrUpdatedAt"] ==
                            DBNull.Value
                                ? null
                                : reader["QrUpdatedAt"]
                    });
                }


                // =================================================
                // 10. TRẢ KẾT QUẢ
                // =================================================

                return Ok(new
                {
                    success = true,

                    database = database,

                    search = search,

                    page = page,

                    pageSize = pageSize,

                    totalCount = totalCount,

                    totalPages = totalPages,

                    qrCount = qrCount,

                    missingQrCount =
        items.Count - qrCount,

                    items = items
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }
        [HttpGet]
        [Route("/api/assetqr/qr-list")]
        public async Task<IActionResult> ListQrCodes(
    string objectType)
        {
            if (string.IsNullOrWhiteSpace(objectType))
            {
                objectType = "asset";
            }

            objectType = objectType.Trim().ToLowerInvariant();

            if (objectType != "asset" &&
                objectType != "product")
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Loại đối tượng không hợp lệ."
                });
            }

            var connectionString =
                _configuration.GetConnectionString(
                    "DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message =
                        "Không tìm thấy DefaultConnection."
                });
            }

            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();

                const string sql = @"
SELECT
    Id,
    ObjectType,
    ObjectCode,
    ObjectName,
    QrText,
    CreatedAt,
    UpdatedAt
FROM dbo.AssetQrCode
WHERE ObjectType = @ObjectType
ORDER BY ObjectCode;
";

                await using var command =
                    new SqlCommand(sql, connection);

                command.Parameters.AddWithValue(
                    "@ObjectType",
                    objectType);

                await using var reader =
                    await command.ExecuteReaderAsync();

                var items =
                    new List<object>();

                while (await reader.ReadAsync())
                {
                    items.Add(new
                    {
                        id = reader["Id"],

                        objectType =
                            reader["ObjectType"]?.ToString(),

                        objectCode =
                            reader["ObjectCode"]?.ToString(),

                        objectName =
                            reader["ObjectName"]?.ToString(),

                        qrText =
                            reader["QrText"]?.ToString(),

                        createdAt =
                            reader["CreatedAt"],

                        updatedAt =
                            reader["UpdatedAt"]
                    });
                }

                return Ok(new
                {
                    success = true,
                    objectType,
                    count = items.Count,
                    items
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }
        [HttpPost]
        [Route("/api/assetqr/create")]
        public async Task<IActionResult> CreateQr(
            string database,
    [FromBody] CreateQrRequest request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Dữ liệu không hợp lệ."
                });
            }

            var objectType =
                (request.ObjectType ?? "")
                .Trim()
                .ToLowerInvariant();

            var objectCode =
                (request.ObjectCode ?? "")
                .Trim();

            var objectName =
                (request.ObjectName ?? "")
                .Trim();

            if (objectType != "asset" &&
                objectType != "product")
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Loại đối tượng không hợp lệ."
                });
            }

            if (string.IsNullOrWhiteSpace(objectCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Thiếu mã đối tượng."
                });
            }

            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa chọn Data SMILE."
                });
            }

            database = database.Trim();

            if (!Regex.IsMatch(
                    database,
                    @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Tên Data không hợp lệ."
                });
            }

            var server =
                _configuration["SmileServer"];

            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Chưa cấu hình SmileServer."
                });
            }

            var connectionString =
                "Server=" +
                server +
                ";" +
                "Database=" +
                database +
                ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=10;";

            try
            {
                await using var connection =
                    new SqlConnection(connectionString);

                await connection.OpenAsync();

                const string checkSql = @"
SELECT
    Id,
    ObjectType,
    ObjectCode,
    ObjectName,
    QrText,
    CreatedAt
FROM dbo.AssetQrCode
WHERE ObjectType = @ObjectType
  AND ObjectCode = @ObjectCode;
";

                await using var checkCommand =
                    new SqlCommand(
                        checkSql,
                        connection);

                checkCommand.Parameters.AddWithValue(
                    "@ObjectType",
                    objectType);

                checkCommand.Parameters.AddWithValue(
                    "@ObjectCode",
                    objectCode);

                await using var reader =
                    await checkCommand.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    var existing = new
                    {
                        id = reader["Id"],
                        objectType =
                            reader["ObjectType"]?.ToString(),
                        objectCode =
                            reader["ObjectCode"]?.ToString(),
                        objectName =
                            reader["ObjectName"]?.ToString(),
                        qrText =
                            reader["QrText"]?.ToString(),
                        createdAt =
                            reader["CreatedAt"]
                    };

                    return Ok(new
                    {
                        success = true,
                        alreadyExists = true,
                        item = existing
                    });
                }

                await reader.CloseAsync();

                const string insertSql = @"
INSERT INTO dbo.AssetQrCode
(
    ObjectType,
    ObjectCode,
    ObjectName,
    QrText
)
VALUES
(
    @ObjectType,
    @ObjectCode,
    @ObjectName,
    @QrText
);

SELECT CAST(SCOPE_IDENTITY() AS INT);
";

                await using var insertCommand =
                    new SqlCommand(
                        insertSql,
                        connection);

                insertCommand.Parameters.AddWithValue(
                    "@ObjectType",
                    objectType);

                insertCommand.Parameters.AddWithValue(
                    "@ObjectCode",
                    objectCode);

                insertCommand.Parameters.AddWithValue(
                    "@ObjectName",
                    string.IsNullOrWhiteSpace(objectName)
                        ? DBNull.Value
                        : objectName);

                // Giữ nguyên QR hiện tại:
                // QR chứa chính mã đối tượng.
                insertCommand.Parameters.AddWithValue(
                    "@QrText",
                    objectCode);

                var id =
                    await insertCommand.ExecuteScalarAsync();

                return Ok(new
                {
                    success = true,
                    alreadyExists = false,

                    item = new
                    {
                        id,
                        objectType,
                        objectCode,
                        objectName,
                        qrText = objectCode
                    }
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }

        // =========================================================
        // TẠO QR HÀNG LOẠT
        // POST /api/assetqr/create-batch?database=SMILE_BO_FSNT
        // =========================================================

        [HttpPost]
        [Route("/api/assetqr/create-batch")]
        public async Task<IActionResult> CreateQrBatch(
            string database,
            [FromBody] List<CreateQrRequest>? requests)
        {
            // =========================================================
            // 1. Kiểm tra Database
            // =========================================================

            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa chọn Data SMILE."
                });
            }

            database = database.Trim();

            if (!Regex.IsMatch(
                database,
                @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message =
                        "Tên Data không hợp lệ. " +
                        "Chỉ được dùng chữ, số và dấu _."
                });
            }

            // =========================================================
            // 2. Kiểm tra danh sách
            // =========================================================

            if (requests == null || requests.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Danh sách tạo QR đang trống."
                });
            }

            // =========================================================
            // 3. Chuẩn hóa dữ liệu
            // =========================================================

            var items = requests
                .Where(x =>
                    x != null &&
                    !string.IsNullOrWhiteSpace(x.ObjectCode))
                .Select(x => new
                {
                    ObjectType =
                        string.IsNullOrWhiteSpace(x.ObjectType)
                            ? "asset"
                            : x.ObjectType
                                .Trim()
                                .ToLowerInvariant(),

                    ObjectCode =
                        x.ObjectCode!.Trim(),

                    ObjectName =
                        string.IsNullOrWhiteSpace(x.ObjectName)
                            ? null
                            : x.ObjectName.Trim()
                })
                .Where(x =>
                    x.ObjectType == "asset")
                .GroupBy(
                    x => x.ObjectCode,
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

            if (items.Count == 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Không có AssetItemCode hợp lệ."
                });
            }

            // =========================================================
            // 4. Lấy SmileServer
            // =========================================================

            var server =
                _configuration["SmileServer"];

            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message =
                        "Chưa cấu hình SmileServer."
                });
            }

            // =========================================================
            // 5. QUAN TRỌNG:
            //    Kết nối trực tiếp vào database SMILE được chọn
            //
            //    KHÔNG dùng DefaultConnection
            // =========================================================

            var connectionString =
                "Server=" +
                server +
                ";" +
                "Database=" +
                database +
                ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=10;";

            try
            {
                await using var connection =
                    new SqlConnection(
                        connectionString);

                await connection.OpenAsync();

                // =====================================================
                // 6. Kiểm tra bảng AssetQrCode
                // =====================================================

                const string checkTableSql = @"
SELECT COUNT(*)
FROM sys.tables
WHERE object_id = OBJECT_ID('dbo.AssetQrCode');
";

                await using (var checkTableCommand =
                    new SqlCommand(
                        checkTableSql,
                        connection))
                {
                    var tableExists =
                        Convert.ToInt32(
                            await checkTableCommand
                                .ExecuteScalarAsync());

                    if (tableExists == 0)
                    {
                        return StatusCode(500, new
                        {
                            success = false,
                            database = database,
                            message =
                                "Database \"" +
                                database +
                                "\" không có bảng dbo.AssetQrCode."
                        });
                    }
                }

                // =====================================================
                // 7. Tạo bảng tạm
                // =====================================================

                const string createTempTableSql = @"
CREATE TABLE #IncomingQr
(
    ObjectType NVARCHAR(50) NOT NULL,
    ObjectCode NVARCHAR(500) NOT NULL,
    ObjectName NVARCHAR(MAX) NULL,
    QrText NVARCHAR(500) NOT NULL
);
";

                await using (var createTempCommand =
                    new SqlCommand(
                        createTempTableSql,
                        connection))
                {
                    await createTempCommand
                        .ExecuteNonQueryAsync();
                }

                // =====================================================
                // 8. Chuẩn bị DataTable
                // =====================================================

                var table =
                    new System.Data.DataTable();

                table.Columns.Add(
                    "ObjectType",
                    typeof(string));

                table.Columns.Add(
                    "ObjectCode",
                    typeof(string));

                table.Columns.Add(
                    "ObjectName",
                    typeof(string));

                table.Columns.Add(
                    "QrText",
                    typeof(string));

                foreach (var item in items)
                {
                    var row =
                        table.NewRow();

                    row["ObjectType"] =
                        item.ObjectType;

                    row["ObjectCode"] =
                        item.ObjectCode;

                    row["ObjectName"] =
                        string.IsNullOrWhiteSpace(
                            item.ObjectName)
                            ? DBNull.Value
                            : item.ObjectName;

                    // QR chứa chính mã đối tượng
                    row["QrText"] =
                        item.ObjectCode;

                    table.Rows.Add(row);
                }

                // =====================================================
                // 9. Đẩy toàn bộ 6.667 mã vào SQL một lần
                // =====================================================

                using (var bulkCopy =
                    new SqlBulkCopy(connection))
                {
                    bulkCopy.DestinationTableName =
                        "#IncomingQr";

                    bulkCopy.BatchSize = 2000;

                    bulkCopy.BulkCopyTimeout = 120;

                    bulkCopy.ColumnMappings.Add(
                        "ObjectType",
                        "ObjectType");

                    bulkCopy.ColumnMappings.Add(
                        "ObjectCode",
                        "ObjectCode");

                    bulkCopy.ColumnMappings.Add(
                        "ObjectName",
                        "ObjectName");

                    bulkCopy.ColumnMappings.Add(
                        "QrText",
                        "QrText");

                    await bulkCopy
                        .WriteToServerAsync(table);
                }

                // =====================================================
                // 10. Insert những mã chưa có
                // =====================================================

                const string insertSql = @"
INSERT INTO dbo.AssetQrCode
(
    ObjectType,
    ObjectCode,
    ObjectName,
    QrText,
    CreatedAt
)
SELECT
    i.ObjectType,
    i.ObjectCode,
    i.ObjectName,
    i.QrText,
    SYSDATETIME()
FROM #IncomingQr i
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.AssetQrCode q
    WHERE q.ObjectType = i.ObjectType
      AND q.ObjectCode = i.ObjectCode
);

SELECT @@ROWCOUNT AS CreatedCount;

SELECT COUNT(*)
FROM #IncomingQr i
WHERE EXISTS
(
    SELECT 1
    FROM dbo.AssetQrCode q
    WHERE q.ObjectType = i.ObjectType
      AND q.ObjectCode = i.ObjectCode
);
";

                int created = 0;
                int alreadyExists = 0;

                await using (var insertCommand =
                    new SqlCommand(
                        insertSql,
                        connection))
                {
                    insertCommand.CommandTimeout =
                        120;

                    await using var reader =
                        await insertCommand
                            .ExecuteReaderAsync();

                    // Số mới tạo
                    if (await reader.ReadAsync())
                    {
                        created =
                            Convert.ToInt32(
                                reader[0]);
                    }

                    // Số đã tồn tại
                    if (await reader.NextResultAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            alreadyExists =
                                Convert.ToInt32(
                                    reader[0]);
                        }
                    }
                }

                // =====================================================
                // 11. Trả kết quả
                // =====================================================

                return Ok(new
                {
                    success = true,

                    database = database,

                    total = items.Count,

                    created = created,

                    alreadyExists =
                        alreadyExists - created,

                    failed = 0,

                    message =
                        "Đã xử lý " +
                        items.Count +
                        " mã QR trong Data " +
                        database +
                        "."
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new
                {
                    success = false,

                    database = database,

                    message =
                        "Lỗi SQL: " +
                        ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,

                    database = database,

                    message =
                        "Lỗi: " +
                        ex.Message
                });
            }
        }
        [HttpGet]
        [Route("/api/assetqr/find")]
        public async Task<IActionResult> FindAsset(
    string database,
    string objectType,
    string objectCode)
        {
            if (string.IsNullOrWhiteSpace(database))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa chọn Data SMILE."
                });
            }

            database = database.Trim();

            if (!Regex.IsMatch(database, @"^[A-Za-z0-9_]+$"))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Tên Data không hợp lệ."
                });
            }

            objectType = string.IsNullOrWhiteSpace(objectType)
                ? "asset"
                : objectType.Trim().ToLowerInvariant();

            objectCode = objectCode?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(objectCode))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Chưa nhập mã đối tượng."
                });
            }

            if (objectType != "asset")
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Hiện chức năng tìm thủ công chỉ hỗ trợ Tài sản."
                });
            }

            var server = _configuration["SmileServer"];

            if (string.IsNullOrWhiteSpace(server))
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Chưa cấu hình SmileServer."
                });
            }

            var connectionString =
                "Server=" + server + ";" +
                "Database=" + database + ";" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "Connection Timeout=10;";

            try
            {
                await using var connection = new SqlConnection(connectionString);

                await connection.OpenAsync();

                const string sql = @"
SELECT TOP 1
    a.AssetItemCode,
    a.RemarkedName,
    a.SerialNumber,
    a.AssetClassCode,
    a.AssetClassName,
    a.DepartmentCode,
    a.LocationCode,
    a.AssetStatus,
    a.InUsed,

    q.Id AS QrId,
    q.ObjectType AS QrObjectType,
    q.ObjectCode AS QrObjectCode,
    q.ObjectName AS QrObjectName,
    q.QrText,
    q.CreatedAt AS QrCreatedAt,
    q.UpdatedAt AS QrUpdatedAt

FROM AssetItem a

OUTER APPLY
(
    SELECT TOP 1
        Id,
        ObjectType,
        ObjectCode,
        ObjectName,
        QrText,
        CreatedAt,
        UpdatedAt
    FROM dbo.AssetQrCode
    WHERE ObjectType = 'asset'
      AND LTRIM(RTRIM(ObjectCode))
          = LTRIM(RTRIM(a.AssetItemCode))
    ORDER BY
        UpdatedAt DESC,
        CreatedAt DESC,
        Id DESC
) q

WHERE LTRIM(RTRIM(a.AssetItemCode))
      = LTRIM(RTRIM(@ObjectCode));
";

                await using var command = new SqlCommand(sql, connection);

                command.Parameters.Add(
                    new SqlParameter("@ObjectCode", SqlDbType.VarChar, 100)
                    {
                        Value = objectCode
                    });

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    return NotFound(new
                    {
                        success = false,
                        message =
                            "Không tìm thấy mã [" +
                            objectCode +
                            "] trong AssetItem của Data " +
                            database + "."
                    });
                }

                var assetCode =
                    reader["AssetItemCode"]?.ToString()?.Trim() ?? "";

                var qrText =
                    reader["QrText"] == DBNull.Value
                        ? ""
                        : reader["QrText"]?.ToString()?.Trim() ?? "";

                bool hasQr = !string.IsNullOrWhiteSpace(qrText);

                return Ok(new
                {
                    success = true,

                    database = database,

                    item = new
                    {
                        objectType = "asset",

                        objectCode = assetCode,

                        objectName =
                            reader["RemarkedName"] == DBNull.Value
                                ? ""
                                : reader["RemarkedName"]?.ToString(),

                        serialNumber =
                            reader["SerialNumber"] == DBNull.Value
                                ? ""
                                : reader["SerialNumber"]?.ToString(),

                        assetClassCode =
                            reader["AssetClassCode"] == DBNull.Value
                                ? ""
                                : reader["AssetClassCode"]?.ToString(),

                        assetClassName =
                            reader["AssetClassName"] == DBNull.Value
                                ? ""
                                : reader["AssetClassName"]?.ToString(),

                        departmentCode =
                            reader["DepartmentCode"] == DBNull.Value
                                ? ""
                                : reader["DepartmentCode"]?.ToString(),

                        locationCode =
                            reader["LocationCode"] == DBNull.Value
                                ? ""
                                : reader["LocationCode"]?.ToString(),

                        assetStatus =
                            reader["AssetStatus"] == DBNull.Value
                                ? ""
                                : reader["AssetStatus"]?.ToString(),

                        inUsed =
                            reader["InUsed"] == DBNull.Value
                                ? ""
                                : reader["InUsed"]?.ToString(),

                        qrId =
                            reader["QrId"] == DBNull.Value
                                ? null
                                : reader["QrId"],

                        qrText = qrText,

                        hasQr = hasQr,

                        qrObjectCode =
                            reader["QrObjectCode"] == DBNull.Value
                                ? ""
                                : reader["QrObjectCode"]?.ToString(),

                        qrObjectName =
                            reader["QrObjectName"] == DBNull.Value
                                ? ""
                                : reader["QrObjectName"]?.ToString(),

                        qrCreatedAt =
                            reader["QrCreatedAt"] == DBNull.Value
                                ? null
                                : reader["QrCreatedAt"],

                        qrUpdatedAt =
                            reader["QrUpdatedAt"] == DBNull.Value
                                ? null
                                : reader["QrUpdatedAt"]
                    }
                });
            }
            catch (SqlException ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi SQL: " + ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi: " + ex.Message
                });
            }
        }
    }
    }
public class CreateQrRequest
{
    public string? ObjectType { get; set; }

    public string? ObjectCode { get; set; }

    public string? ObjectName { get; set; }
}
public class ScanResultRequest
{
    public string? SessionId { get; set; }

    public string? AssetItemCode { get; set; }
}
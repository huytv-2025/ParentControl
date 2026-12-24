using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Data;
using ParentControl.Web.Models;

namespace ParentControl.Web.Controllers
{
    [ApiController]
    [Route("api/document")]
    public class DocumentController : ControllerBase
    {
        private readonly ParentControlDbContext _db;

        public DocumentController(ParentControlDbContext db)
        {
            _db = db;
        }

        // =====================================================
        // LƯU THÔNG TIN CCCD / PASSPORT
        // POST: /api/document/save
        // =====================================================

        [HttpPost("save")]
        public async Task<IActionResult> Save(
            [FromBody] DocumentScan model)
        {
            try
            {
                if (model == null)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Dữ liệu không hợp lệ."
                    });
                }

                if (string.IsNullOrWhiteSpace(model.DocumentType))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Chưa xác định loại giấy tờ."
                    });
                }

                model.CreatedAt = DateTime.Now;

                _db.DocumentScans.Add(model);

                await _db.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    id = model.Id,
                    message = "Đã lưu thông tin thành công."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }


        // =====================================================
        // LẤY DANH SÁCH CCCD / PASSPORT
        // GET: /api/document/list
        // =====================================================

        [HttpGet("list")]
        public async Task<IActionResult> List()
        {
            try
            {
                var data = await _db.DocumentScans
                    .OrderByDescending(x => x.CreatedAt)
                    .ToListAsync();

                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }


        // =====================================================
        // LẤY 1 GIẤY TỜ
        // GET: /api/document/5
        // =====================================================

        [HttpGet("{id:long}")]
        public async Task<IActionResult> Get(long id)
        {
            try
            {
                var data = await _db.DocumentScans
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (data == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy dữ liệu."
                    });
                }

                return Ok(data);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}
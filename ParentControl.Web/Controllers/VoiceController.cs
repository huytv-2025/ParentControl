using Microsoft.AspNetCore.Mvc;

namespace ParentControl.Web.Controllers
{
    [ApiController]
    [Route("api/voice")]
    public class VoiceController : ControllerBase
    {
        private readonly IWebHostEnvironment _environment;

        public VoiceController(
            IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> Upload(
            IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(
                    new
                    {
                        message = "Không có file audio"
                    });
            }

            string folder =
                Path.Combine(
                    _environment.WebRootPath,
                    "voice");

            Directory.CreateDirectory(folder);

            string fileName =
                Guid.NewGuid().ToString()
                + ".webm";

            string filePath =
                Path.Combine(
                    folder,
                    fileName);

            using (var stream =
                   new FileStream(
                       filePath,
                       FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            string audioUrl =
                $"{Request.Scheme}://{Request.Host}/voice/{fileName}";

            return Ok(
                new
                {
                    audioUrl
                });
        }
    }
}
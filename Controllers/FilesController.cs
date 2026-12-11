using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.Services;
using static QLNhanSu.DTOs.FileUploadDbDto;

namespace QLNhanSu.Controllers
{
    /// <summary>
    /// Upload và tải file ảnh / minh chứng (lưu trực tiếp trong database).
    /// </summary>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class FilesController : ControllerBase
    {
        private readonly IFileService _fileService;

        public FilesController(IFileService fileService)
        {
            _fileService = fileService;
        }

        [HttpGet("avatar")]
        public async Task<IActionResult> GetCurrentAvatar()
        {
            var avatar = await _fileService.GetCurrentAvatarAsync();

            if (avatar == null)
                return NotFound();

            Response.Headers.CacheControl = "no-store";
            return File(avatar.Content, avatar.ContentType);
        }

        [HttpPut("avatar/{id:int}")]
        public async Task<IActionResult> SetCurrentAvatar(int id)
        {
            await _fileService.SetCurrentAvatarAsync(id);
            return NoContent();
        }

        /// <summary>Upload một file ảnh (jpg, jpeg, png, gif, webp, bmp), dung lượng tối đa 1MB.</summary>
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Upload([FromForm] UploadFileDto dto)
        {
            var result = await _fileService.UploadFileAsync(dto.File);
            return Ok(result);
        }

        /// <summary>Upload file minh chứng nghỉ phép (PDF hoặc ảnh, tối đa 5MB).</summary>
        [HttpPost("upload-evidence")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadEvidence([FromForm] UploadFileDto dto)
        {
            var result = await _fileService.UploadEvidenceFileAsync(dto.File);
            return Ok(result);
        }

        /// <summary>Tải về một file đã upload theo Id.</summary>
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Download(int id)
        {
            var fileDto = await _fileService.GetFileForDownloadAsync(id);

            if (fileDto == null)
                throw new Exceptions.NotFoundException("Không tìm thấy file yêu cầu.");

            return File(fileDto.Content, fileDto.ContentType, fileDto.FileName);
        }
    }
}
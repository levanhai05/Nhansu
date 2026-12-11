using Microsoft.AspNetCore.Http;
using static QLNhanSu.DTOs.FileUploadDbDto;

namespace QLNhanSu.Services
{
    public interface IFileService
    {
        Task<FileResponseDto> UploadFileAsync(IFormFile file);
        Task<FileResponseDto> UploadEvidenceFileAsync(IFormFile file);
        Task<FileDownloadDto?> GetFileForDownloadAsync(int id);
        Task<FileDownloadDto?> GetCurrentAvatarAsync();
        Task SetCurrentAvatarAsync(int fileId);
    }
}
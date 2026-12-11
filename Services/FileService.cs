using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using Microsoft.Extensions.Options;
using QLNhanSu.Data;
using QLNhanSu.Models;
using QLNhanSu.Exceptions;
using QLNhanSu.Repositories;
using QLNhanSu.Settings;
using static QLNhanSu.DTOs.FileUploadDbDto;

namespace QLNhanSu.Services
{
    public class FileService : IFileService
    {
        private readonly IFileRepository _fileRepository;
        private readonly IUserRepository _userRepository;
        private readonly AppDbContext _db;
        private readonly FileSettings _settings;
        private readonly CurrentUserService _current;

        public FileService(
            IFileRepository fileRepository,
            IUserRepository userRepository,
            AppDbContext db,
            IOptions<FileSettings> options,
            CurrentUserService current)
        {
            _fileRepository = fileRepository;
            _userRepository = userRepository;
            _db = db;
            _settings = options.Value;
            _current = current;
        }

        public async Task<FileResponseDto> UploadFileAsync(IFormFile file)
        {
            var actor = await _current.GetAsync();
            if (file == null || file.Length == 0)
                throw new ArgumentException("File không hợp lệ.");

            if (file.Length > _settings.MaxFileSizeInBytes)
                throw new ArgumentException($"File vượt quá dung lượng tối đa {_settings.MaxFileSizeInMB}MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var allowed = _settings.AllowedExtensions;
            if (!allowed.Contains(extension, StringComparer.OrdinalIgnoreCase)
                || !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException($"Chỉ cho phép upload file ảnh ({string.Join(", ", allowed.Select(e => e.TrimStart('.')))}).");

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);

            if (memoryStream.Length > _settings.MaxFileSizeInBytes)
                throw new ArgumentException("File vượt quá dung lượng cho phép.");

            var (content, detectedMime) = SanitizeImage(memoryStream.ToArray(), extension, _settings.MaxFileSizeInBytes);

            var storedFile = new StoredFile
            {
                OwnerUserId = actor.Id,
                FileName = Path.GetFileName(file.FileName),
                ContentType = detectedMime,
                Content = content,
                Length = content.LongLength
            };

            var createdFile = await _fileRepository.AddAsync(storedFile);

            return new FileResponseDto
            {
                Id = createdFile.Id,
                FileName = createdFile.FileName,
                Size = createdFile.Length,
                UploadedAt = createdFile.UploadedAt
            };
        }

        public async Task<FileResponseDto> UploadEvidenceFileAsync(IFormFile file)
        {
            var actor = await _current.GetAsync();
            if (file == null || file.Length == 0)
                throw new ArgumentException("File minh chứng không hợp lệ.");

            if (file.Length > _settings.EvidenceMaxFileSizeInBytes)
                throw new ArgumentException($"File minh chứng vượt quá dung lượng tối đa {_settings.EvidenceMaxFileSizeInMB}MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!_settings.EvidenceAllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"Chỉ cho phép upload file minh chứng ({string.Join(", ", _settings.EvidenceAllowedExtensions)}).");

            using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            if (memoryStream.Length > _settings.EvidenceMaxFileSizeInBytes)
                throw new ArgumentException("File minh chứng vượt quá dung lượng cho phép.");

            var rawBytes = memoryStream.ToArray();
            byte[] finalBytes;
            string finalMime;

            if (extension == ".pdf")
            {
                if (rawBytes.Length < 5 ||
                    rawBytes[0] != (byte)'%' ||
                    rawBytes[1] != (byte)'P' ||
                    rawBytes[2] != (byte)'D' ||
                    rawBytes[3] != (byte)'F' ||
                    rawBytes[4] != (byte)'-')
                {
                    throw new ArgumentException("File PDF minh chứng không đúng định dạng.");
                }

                finalBytes = rawBytes;
                finalMime = "application/pdf";
            }
            else
            {
                (finalBytes, finalMime) = SanitizeImage(rawBytes, extension, _settings.EvidenceMaxFileSizeInBytes);
            }

            var storedFile = new StoredFile
            {
                OwnerUserId = actor.Id,
                FileName = Path.GetFileName(file.FileName),
                ContentType = finalMime,
                Content = finalBytes,
                Length = finalBytes.LongLength
            };

            var createdFile = await _fileRepository.AddAsync(storedFile);

            return new FileResponseDto
            {
                Id = createdFile.Id,
                FileName = createdFile.FileName,
                Size = createdFile.Length,
                UploadedAt = createdFile.UploadedAt
            };
        }

        private static (byte[] Content, string MimeType) SanitizeImage(byte[] content, string extension, long maxBytes)
        {
            try
            {
                var format = Image.DetectFormat(content);
                var expected = extension switch
                {
                    ".jpg" or ".jpeg" => "JPEG",
                    ".png" => "PNG",
                    ".gif" => "GIF",
                    ".webp" => "WEBP",
                    ".bmp" => "BMP",
                    _ => ""
                };
                if (!string.Equals(format.Name, expected, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Nội dung ảnh không khớp phần mở rộng.");
                var info = Image.Identify(content);
                if (info.Width <= 0 || info.Height <= 0 ||
                    (long)info.Width * info.Height > 12_000_000)
                    throw new ArgumentException("Kích thước ảnh không hợp lệ hoặc quá lớn.");
                using var image = Image.Load(new DecoderOptions { MaxFrames = 1, SkipMetadata = true }, content);
                using var clean = new MemoryStream();
                image.Save(clean, format);
                content = clean.ToArray();
                if (content.LongLength > maxBytes)
                    throw new ArgumentException("Ảnh sau xử lý vượt quá dung lượng cho phép.");
                return (content, format.DefaultMimeType);
            }
            catch (UnknownImageFormatException)
            { throw new ArgumentException("File không phải ảnh hợp lệ."); }
            catch (InvalidImageContentException)
            { throw new ArgumentException("Dữ liệu ảnh bị hỏng."); }
            catch (NotSupportedException)
            { throw new ArgumentException("Định dạng ảnh không được hỗ trợ."); }
        }

        public async Task<FileDownloadDto?> GetCurrentAvatarAsync()
        {
            var actor = await _current.GetAsync();
            var user = await _userRepository.GetByIdAsync(actor.Id);

            if (user?.AvatarFileId == null)
                return null;

            var file = await _fileRepository.GetByIdAsync(user.AvatarFileId.Value);

            if (file == null || file.OwnerUserId != actor.Id)
                return null;

            return new FileDownloadDto
            {
                Content = file.Content,
                ContentType = file.ContentType,
                FileName = file.FileName
            };
        }

        public async Task SetCurrentAvatarAsync(int fileId)
        {
            var actor = await _current.GetAsync();
            var file = await _fileRepository.GetByIdAsync(fileId);

            if (file == null)
                throw new NotFoundException("Không tìm thấy ảnh.");

            if (file.OwnerUserId != actor.Id ||
                string.IsNullOrWhiteSpace(file.ContentType) ||
                !file.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                throw new AppException("Bạn không có quyền sử dụng ảnh này.", 403);
            }

            var user = await _userRepository.GetByIdAsync(actor.Id);

            if (user == null)
                throw new NotFoundException("Không tìm thấy tài khoản.");

            user.AvatarFileId = file.Id;
            await _userRepository.SaveChangesAsync();
        }

        public async Task<FileDownloadDto?> GetFileForDownloadAsync(int id)
        {
            var actor = await _current.GetAsync();
            var file = await _fileRepository.GetByIdAsync(id);
            if (file == null) return null;

            var isHrLeaveEvidence = actor.Role == "HR" &&
                await _db.LeaveRequests.AsNoTracking().AnyAsync(l => l.EvidenceFileId == id);

            if (actor.Role != "Admin" && file.OwnerUserId != actor.Id && !isHrLeaveEvidence)
                return null;

            return new FileDownloadDto
            {
                Content = file.Content,
                ContentType = file.ContentType,
                FileName = file.FileName
            };
        }
    }
}
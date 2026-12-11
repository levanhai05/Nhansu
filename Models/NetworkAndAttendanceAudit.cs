using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    /// <summary>Cấu hình mạng Wi-Fi / cổng xác thực nội bộ của trường. Không bao giờ lưu mật khẩu văn bản thuần.</summary>
    public class SchoolNetworkConfig
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>Tên SSID chỉ phục vụ hiển thị quản trị; Backend không tin cậy SSID do trình duyệt tự gửi lên.</summary>
        [MaxLength(100)]
        public string? SsidDisplay { get; set; }

        /// <summary>Dải IP/CIDR VLAN nội bộ của khuôn viên trường (vd: 10.10.0.0/16,172.16.10.0/24).</summary>
        [MaxLength(500)]
        public string AllowedSubnets { get; set; } = string.Empty;

        /// <summary>Cơ chế xác thực: GatewayToken, RadiusSession, TrustedSubnet.</summary>
        [Required]
        [MaxLength(30)]
        public string VerificationMethod { get; set; } = "GatewayToken";

        /// <summary>Hash PBKDF2-SHA256 của mã xác thực cổng mạng/RADIUS (tuyệt đối không lưu plain text).</summary>
        public byte[]? SecretHash { get; set; }
        public byte[]? SecretSalt { get; set; }

        [MaxLength(300)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }
    }

    /// <summary>Phiên xác thực mạng được ghi nhận từ hạ tầng RADIUS / Captive Portal nội bộ.</summary>
    public class RadiusNetworkSession
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        public int? EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }

        public int NetworkConfigId { get; set; }
        public SchoolNetworkConfig? NetworkConfig { get; set; }

        [Required]
        [MaxLength(64)]
        public string SessionTokenHash { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? ClientIp { get; set; }

        [MaxLength(100)]
        public string? GatewayNode { get; set; }

        public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAtUtc { get; set; }
        public bool IsRevoked { get; set; } = false;
    }

    /// <summary>Lịch sử chỉnh sửa và xử lý ngoại lệ chấm công.</summary>
    public class AttendanceAuditLog
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int AttendanceRecordId { get; set; }
        public AttendanceRecord? AttendanceRecord { get; set; }

        [Required]
        [MaxLength(40)]
        public string Action { get; set; } = string.Empty; // CheckIn, CheckOut, ExceptionCreate, ManualEdit

        public string? OldValuesJson { get; set; }
        public string? NewValuesJson { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }

        [Required]
        public int ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }

        public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    }
}

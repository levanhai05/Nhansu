using System.ComponentModel.DataAnnotations;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.DTOs.Calendar
{
    public class SchoolCalendarEventDto
    {
        public int Id { get; set; }
        public int Year { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string Title { get; set; } = string.Empty;
        public string EventType { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public string AppliesToGroup { get; set; } = string.Empty;
        public string? Note { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class SchoolCalendarEventCreateDto
    {
        [Range(2000, 2100)]
        public int Year { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(PublicHoliday|SchoolHoliday|CompensatoryLeave|SpecialWorkday)$",
            ErrorMessage = "EventType phải là PublicHoliday, SchoolHoliday, CompensatoryLeave hoặc SpecialWorkday.")]
        public string EventType { get; set; } = "PublicHoliday";

        public bool IsPaid { get; set; } = true;

        [Required]
        [RegularExpression("^(All|Lecturer|SupportStaff)$",
            ErrorMessage = "AppliesToGroup phải là All, Lecturer hoặc SupportStaff.")]
        public string AppliesToGroup { get; set; } = "All";

        [MaxLength(500)]
        public string? Note { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class SchoolCalendarQueryDto : PaginationParameters
    {
        public int? Year { get; set; }
        public string? EventType { get; set; }
        public string? AppliesToGroup { get; set; }
        public bool? IncludeInactive { get; set; }
    }

    public class SchoolNetworkConfigDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? SsidDisplay { get; set; }
        public string AllowedSubnets { get; set; } = string.Empty;
        public string VerificationMethod { get; set; } = string.Empty;
        public bool HasSecretConfigured { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }

    public class SchoolNetworkConfigCreateDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? SsidDisplay { get; set; }

        [MaxLength(500)]
        public string AllowedSubnets { get; set; } = string.Empty;

        [Required]
        [RegularExpression("^(GatewayToken|RadiusSession|TrustedSubnet)$",
            ErrorMessage = "VerificationMethod phải là GatewayToken, RadiusSession hoặc TrustedSubnet.")]
        public string VerificationMethod { get; set; } = "GatewayToken";

        /// <summary>Khóa xác thực từ RADIUS/Captive Portal (chỉ ghi nhận để băm PBKDF2, không bao giờ trả ra hoặc lưu plain text).</summary>
        [MaxLength(200)]
        public string? NetworkSecret { get; set; }

        [MaxLength(300)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class NetworkStatusResponseDto
    {
        public bool IsVerified { get; set; }
        public string EnforcementMode { get; set; } = string.Empty;
        public string VerificationSource { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? ClientIp { get; set; }
        public int? MatchedNetworkConfigId { get; set; }
        public string? MatchedNetworkName { get; set; }
        public bool RequiresProductionInfrastructure { get; set; }
        public string InfrastructureNote { get; set; } = string.Empty;
    }

    public class RadiusSessionRegisterDto
    {
        [Range(1, int.MaxValue)]
        public int NetworkConfigId { get; set; }

        public int? EmployeeId { get; set; }
        public int? UserId { get; set; }

        [Required, MaxLength(200)]
        public string GatewaySharedSecret { get; set; } = string.Empty;

        [MaxLength(64)]
        public string? ClientIp { get; set; }

        [MaxLength(100)]
        public string? GatewayNode { get; set; }

        [Range(60, 86400)]
        public int TtlSeconds { get; set; } = 3600;
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    public class AttendanceRecord
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }

        public Employee? Employee { get; set; }

        // Ngày làm việc theo múi giờ Việt Nam
        public DateTime WorkDate { get; set; }

        // Thời gian lưu trong database theo UTC
        public DateTime CheckInUtc { get; set; }

        public DateTime? CheckOutUtc { get; set; }

        // Số phút đi muộn
        public int LateMinutes { get; set; }

        // Số phút về sớm
        public int EarlyLeaveMinutes { get; set; }

        // Tổng số phút làm việc
        public int WorkedMinutes { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }

        // Snapshot ca làm việc tại thời điểm chấm công.
        public int? WorkShiftId { get; set; }

        [MaxLength(100)]
        public string? ShiftName { get; set; }

        public TimeSpan? ShiftStartTime { get; set; }

        public TimeSpan? ShiftEndTime { get; set; }

        public TimeSpan? ShiftBreakStartTime { get; set; }

        public TimeSpan? ShiftBreakEndTime { get; set; }

        public int? ShiftGraceMinutes { get; set; }

        /// <summary>Loại chấm công: Daily (Nhân viên hỗ trợ), Teaching (Lịch dạy gốc), MakeupTeaching (Lịch dạy bù), Exception (Ngoại lệ).</summary>
        [Required]
        [MaxLength(30)]
        public string AttendanceType { get; set; } = "Daily";

        public int? TeachingScheduleId { get; set; }
        public TeachingSchedule? TeachingSchedule { get; set; }

        public int? MakeupScheduleId { get; set; }
        public MakeupSchedule? MakeupSchedule { get; set; }

        public int? NetworkConfigId { get; set; }
        public SchoolNetworkConfig? NetworkConfig { get; set; }

        /// <summary>Nguồn xác thực mạng: CampusGatewayToken, RadiusSession, CampusSubnet, ManualHR, DevLocalhost.</summary>
        [MaxLength(50)]
        public string? VerificationSource { get; set; }

        [MaxLength(300)]
        public string? VerificationDetail { get; set; }

        public bool IsException { get; set; } = false;

        public DateTime? UpdatedAtUtc { get; set; }
        public int? UpdatedByUserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<AttendanceAuditLog> AuditLogs { get; set; } = new List<AttendanceAuditLog>();
    }
}


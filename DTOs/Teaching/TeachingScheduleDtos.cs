using System.ComponentModel.DataAnnotations;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.DTOs.Teaching
{
    public class ClassPeriodDto
    {
        public int Id { get; set; }
        public int PeriodNumber { get; set; }
        public string Label { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int GraceMinutes { get; set; }
        public bool IsActive { get; set; }
    }

    public class ClassPeriodUpdateDto
    {
        [Required, MaxLength(50)]
        public string Label { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        [Range(0, 60)]
        public int GraceMinutes { get; set; } = 10;
        public bool IsActive { get; set; } = true;
    }

    public class TeachingScheduleDto
    {
        public int Id { get; set; }
        public int LecturerId { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public DateTime TeachingDate { get; set; }
        public int StartPeriod { get; set; }
        public int EndPeriod { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string RoomName { get; set; } = string.Empty;
        public int AssignedByUserId { get; set; }
        public string? AssignedByUsername { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string? ApprovedByUsername { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Note { get; set; }
        public bool HasApprovedMakeup { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class TeachingScheduleCreateDto
    {
        [Range(1, int.MaxValue)]
        public int LecturerId { get; set; }

        [Required, MaxLength(150)]
        public string SubjectName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        public DateTime TeachingDate { get; set; }

        [Range(1, 20)]
        public int StartPeriod { get; set; }

        [Range(1, 20)]
        public int EndPeriod { get; set; }

        [Required, MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Note { get; set; }

        /// <summary>Admin/HR có thể duyệt ngay khi phân công (mặc định true nếu Admin/HR tạo).</summary>
        public bool AutoApprove { get; set; } = true;
    }

    public class TeachingScheduleQueryDto : PaginationParameters
    {
        public int? LecturerId { get; set; }
        public string? ClassName { get; set; }
        public string? SubjectName { get; set; }
        public string? RoomName { get; set; }
        public string? Status { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        /// <summary>day, week, month (tùy chọn để tham chiếu).</summary>
        public string? ViewMode { get; set; }
    }

    public class MakeupScheduleDto
    {
        public int Id { get; set; }
        public int LecturerId { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public int OriginalScheduleId { get; set; }
        public DateTime OriginalDate { get; set; }
        public int OriginalStartPeriod { get; set; }
        public int OriginalEndPeriod { get; set; }
        public string OriginalRoomName { get; set; } = string.Empty;
        public DateTime MakeupDate { get; set; }
        public int StartPeriod { get; set; }
        public int EndPeriod { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public string ClassName { get; set; } = string.Empty;
        public string RoomName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public int CreatedByUserId { get; set; }
        public string? CreatedByUsername { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string? ApprovedByUsername { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? RejectionReason { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class MakeupScheduleCreateDto
    {
        [Range(1, int.MaxValue)]
        public int OriginalScheduleId { get; set; }

        [Required]
        public DateTime MakeupDate { get; set; }

        [Range(1, 20)]
        public int StartPeriod { get; set; }

        [Range(1, 20)]
        public int EndPeriod { get; set; }

        [Required, MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class MakeupScheduleDecisionDto
    {
        [Required]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Trạng thái duyệt chỉ nhận Approved hoặc Rejected.")]
        public string Status { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? RejectionReason { get; set; }
    }

    public class MakeupScheduleHistoryDto
    {
        public int Id { get; set; }
        public int MakeupScheduleId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? OldStatus { get; set; }
        public string? NewStatus { get; set; }
        public string? Detail { get; set; }
        public int ChangedByUserId { get; set; }
        public string? ChangedByUsername { get; set; }
        public DateTime ChangedAtUtc { get; set; }
    }

    public class MakeupScheduleQueryDto : PaginationParameters
    {
        public int? LecturerId { get; set; }
        public string? Status { get; set; }
        public string? SearchTerm { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}

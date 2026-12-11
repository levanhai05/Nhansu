using System.ComponentModel.DataAnnotations;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.DTOs.Attendance
{
    public class AttendanceDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string StaffGroup { get; set; } = string.Empty;
        public DateTime WorkDate { get; set; }
        public DateTime CheckInUtc { get; set; }
        public DateTime? CheckOutUtc { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public int WorkedMinutes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Note { get; set; }
        public string? ShiftName { get; set; }
        public TimeSpan? ShiftStartTime { get; set; }
        public TimeSpan? ShiftEndTime { get; set; }

        public string AttendanceType { get; set; } = "Daily";
        public int? TeachingScheduleId { get; set; }
        public int? MakeupScheduleId { get; set; }
        public string? SubjectName { get; set; }
        public string? ClassName { get; set; }
        public string? RoomName { get; set; }
        public string? PeriodRange { get; set; }
        public string? VerificationSource { get; set; }
        public string? VerificationDetail { get; set; }
        public bool IsException { get; set; }
    }

    public class AttendanceSummaryDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int TotalWorkDays { get; set; }
        public int CompletedDays { get; set; }
        public int MissingCheckoutDays { get; set; }
        public int LateDays { get; set; }
        public int EarlyLeaveDays { get; set; }
        public int TotalLateMinutes { get; set; }
        public int TotalEarlyLeaveMinutes { get; set; }
        public int TotalWorkedMinutes { get; set; }
        public List<AttendanceDto> Records { get; set; } = new();
    }

    public class CheckInRequestDto
    {
        public int? TeachingScheduleId { get; set; }
        public int? MakeupScheduleId { get; set; }
        [MaxLength(500)]
        public string? Note { get; set; }
    }

    public class CheckOutRequestDto
    {
        public int? AttendanceRecordId { get; set; }
    }

    public class TodaySessionItemDto
    {
        public string SessionType { get; set; } = string.Empty; // Teaching, MakeupTeaching, WorkShift
        public int? TeachingScheduleId { get; set; }
        public int? MakeupScheduleId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Subtitle { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int GraceMinutes { get; set; }
        public AttendanceDto? Attendance { get; set; }
    }

    public class TodayAttendanceStatusDto
    {
        public DateTime Today { get; set; }
        public string StaffGroup { get; set; } = string.Empty;
        public bool IsAttendanceRequiredToday { get; set; }
        public string RequirementMessage { get; set; } = string.Empty;
        public bool IsHolidayToday { get; set; }
        public string? HolidayTitle { get; set; }
        public bool NetworkVerified { get; set; }
        public string NetworkVerificationSource { get; set; } = string.Empty;
        public string NetworkMessage { get; set; } = string.Empty;
        public List<TodaySessionItemDto> Sessions { get; set; } = new();
    }

    public class AttendanceExceptionCreateDto
    {
        [Range(1, int.MaxValue)]
        public int EmployeeId { get; set; }

        [Required]
        public DateTime WorkDate { get; set; }

        [Required]
        public DateTime CheckInLocal { get; set; }

        public DateTime? CheckOutLocal { get; set; }

        public int? TeachingScheduleId { get; set; }
        public int? MakeupScheduleId { get; set; }

        [Required, MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class AttendanceManualUpdateDto
    {
        [Required]
        public DateTime CheckInLocal { get; set; }

        public DateTime? CheckOutLocal { get; set; }

        [Required, MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class AttendanceAuditLogDto
    {
        public int Id { get; set; }
        public int AttendanceRecordId { get; set; }
        public string Action { get; set; } = string.Empty;
        public string? OldValuesJson { get; set; }
        public string? NewValuesJson { get; set; }
        public string? Reason { get; set; }
        public int ChangedByUserId { get; set; }
        public string? ChangedByUsername { get; set; }
        public DateTime ChangedAtUtc { get; set; }
    }

    public class AttendanceHistoryQueryDto : PaginationParameters
    {
        public int? EmployeeId { get; set; }
        public int? DepartmentId { get; set; }
        public string? StaffGroup { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? AttendanceType { get; set; }
    }
}

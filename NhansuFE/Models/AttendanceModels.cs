namespace NhansuFE.Models;

public class AttendanceRecordVm
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public string StaffGroup { get; set; } = "";
    public DateTime WorkDate { get; set; }
    public DateTime CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }
    public int LateMinutes { get; set; }
    public int EarlyLeaveMinutes { get; set; }
    public int WorkedMinutes { get; set; }
    public string Status { get; set; } = "";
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

public class AttendanceSummaryVm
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
    public List<AttendanceRecordVm> Records { get; set; } = new();
}

public class TodaySessionItemVm
{
    public string SessionType { get; set; } = "";
    public int? TeachingScheduleId { get; set; }
    public int? MakeupScheduleId { get; set; }
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int GraceMinutes { get; set; }
    public AttendanceRecordVm? Attendance { get; set; }
}

public class TodayAttendanceStatusVm
{
    public DateTime Today { get; set; }
    public string StaffGroup { get; set; } = "";
    public bool IsAttendanceRequiredToday { get; set; }
    public string RequirementMessage { get; set; } = "";
    public bool IsHolidayToday { get; set; }
    public string? HolidayTitle { get; set; }
    public bool NetworkVerified { get; set; }
    public string NetworkVerificationSource { get; set; } = "";
    public string NetworkMessage { get; set; } = "";
    public List<TodaySessionItemVm> Sessions { get; set; } = new();
}

public class AttendanceAuditLogVm
{
    public int Id { get; set; }
    public int AttendanceRecordId { get; set; }
    public string Action { get; set; } = "";
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? Reason { get; set; }
    public int ChangedByUserId { get; set; }
    public string? ChangedByUsername { get; set; }
    public DateTime ChangedAtUtc { get; set; }
}

public class WorkShiftVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public TimeSpan? BreakStartTime { get; set; }
    public TimeSpan? BreakEndTime { get; set; }
    public int GraceMinutes { get; set; }
    public bool IsActive { get; set; }
}

public class WorkShiftCreateVm
{
    public string Name { get; set; } = "";
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public TimeSpan? BreakStartTime { get; set; }
    public TimeSpan? BreakEndTime { get; set; }
    public int GraceMinutes { get; set; } = 5;
}

public class EmployeeShiftAssignmentVm
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public int WorkShiftId { get; set; }
    public string WorkShiftName { get; set; } = "";
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsCurrent { get; set; }
}

public class AssignWorkShiftVm
{
    public int EmployeeId { get; set; }
    public int WorkShiftId { get; set; }
    public DateTime EffectiveFrom { get; set; }
}

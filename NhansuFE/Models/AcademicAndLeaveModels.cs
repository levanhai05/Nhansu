namespace NhansuFE.Models;

public class ClassPeriodVm
{
    public int Id { get; set; }
    public int PeriodNumber { get; set; }
    public string Label { get; set; } = "";
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int GraceMinutes { get; set; }
    public bool IsActive { get; set; }
}

public class TeachingScheduleVm
{
    public int Id { get; set; }
    public int LecturerId { get; set; }
    public string LecturerName { get; set; } = "";
    public string? DepartmentName { get; set; }
    public string SubjectName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public DateTime TeachingDate { get; set; }
    public int StartPeriod { get; set; }
    public int EndPeriod { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string RoomName { get; set; } = "";
    public int AssignedByUserId { get; set; }
    public string? AssignedByUsername { get; set; }
    public string? ApprovedByUsername { get; set; }
    public string Status { get; set; } = "";
    public string? Note { get; set; }
    public bool HasApprovedMakeup { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TeachingScheduleFormVm
{
    public int Id { get; set; }
    public int LecturerId { get; set; }
    public string SubjectName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public DateTime TeachingDate { get; set; } = DateTime.Today;
    public int StartPeriod { get; set; } = 1;
    public int EndPeriod { get; set; } = 3;
    public string RoomName { get; set; } = "";
    public string? Note { get; set; }
    public bool AutoApprove { get; set; } = true;
}

public class MakeupScheduleVm
{
    public int Id { get; set; }
    public int LecturerId { get; set; }
    public string LecturerName { get; set; } = "";
    public int OriginalScheduleId { get; set; }
    public DateTime OriginalDate { get; set; }
    public int OriginalStartPeriod { get; set; }
    public int OriginalEndPeriod { get; set; }
    public string OriginalRoomName { get; set; } = "";
    public DateTime MakeupDate { get; set; }
    public int StartPeriod { get; set; }
    public int EndPeriod { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string SubjectName { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string RoomName { get; set; } = "";
    public string Reason { get; set; } = "";
    public int CreatedByUserId { get; set; }
    public string? CreatedByUsername { get; set; }
    public string? ApprovedByUsername { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public string Status { get; set; } = "";
    public string? RejectionReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class MakeupScheduleFormVm
{
    public int Id { get; set; }
    public int OriginalScheduleId { get; set; }
    public DateTime MakeupDate { get; set; } = DateTime.Today;
    public int StartPeriod { get; set; } = 1;
    public int EndPeriod { get; set; } = 3;
    public string RoomName { get; set; } = "";
    public string Reason { get; set; } = "";
}

public class MakeupScheduleHistoryVm
{
    public int Id { get; set; }
    public int MakeupScheduleId { get; set; }
    public string Action { get; set; } = "";
    public string? OldStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? Detail { get; set; }
    public string? ChangedByUsername { get; set; }
    public DateTime ChangedAtUtc { get; set; }
}

public class SchoolCalendarEventVm
{
    public int Id { get; set; }
    public int Year { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Title { get; set; } = "";
    public string EventType { get; set; } = "";
    public bool IsPaid { get; set; }
    public string AppliesToGroup { get; set; } = "";
    public string? Note { get; set; }
    public bool IsActive { get; set; }
}

public class SchoolCalendarEventFormVm
{
    public int Id { get; set; }
    public int Year { get; set; } = DateTime.Today.Year;
    public DateTime StartDate { get; set; } = DateTime.Today;
    public DateTime EndDate { get; set; } = DateTime.Today;
    public string Title { get; set; } = "";
    public string EventType { get; set; } = "PublicHoliday";
    public bool IsPaid { get; set; } = true;
    public string AppliesToGroup { get; set; } = "All";
    public string? Note { get; set; }
    public bool IsActive { get; set; } = true;
}

public class SchoolNetworkConfigVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? SsidDisplay { get; set; }
    public string AllowedSubnets { get; set; } = "";
    public string VerificationMethod { get; set; } = "";
    public bool HasSecretConfigured { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class NetworkStatusVm
{
    public bool IsVerified { get; set; }
    public string EnforcementMode { get; set; } = "";
    public string VerificationSource { get; set; } = "";
    public string Message { get; set; } = "";
    public string? ClientIp { get; set; }
    public string? MatchedNetworkName { get; set; }
    public bool RequiresProductionInfrastructure { get; set; }
    public string InfrastructureNote { get; set; } = "";
}

public class LeaveTypeConfigVm
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsPaid { get; set; }
    public bool DeductsAnnualQuota { get; set; }
    public bool RequiresEvidence { get; set; }
    public int? MaxDaysPerRequest { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public class LeavePolicyConfigVm
{
    public int Id { get; set; }
    public string StaffGroup { get; set; } = "";
    public decimal BaseAnnualDays { get; set; }
    public int SeniorityStepYears { get; set; }
    public decimal SeniorityBonusDays { get; set; }
    public bool ProrateNewHires { get; set; }
    public decimal MaxCarryOverDays { get; set; }
    public bool IsActive { get; set; }
    public string? Note { get; set; }
}

public class LeaveBalanceVm
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public string StaffGroup { get; set; } = "";
    public string? DepartmentName { get; set; }
    public DateTime HireDate { get; set; }
    public int Year { get; set; }
    public decimal BaseEntitledDays { get; set; }
    public decimal SeniorityDays { get; set; }
    public decimal CarriedOverDays { get; set; }
    public decimal AdjustedDays { get; set; }
    public decimal TotalEntitledDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal PendingAnnualDays { get; set; }
    public decimal RemainingDays { get; set; }
    public decimal AvailableAfterPendingDays { get; set; }
    public decimal UnpaidUsedDays { get; set; }
}

public class LeaveBalanceHistoryVm
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public int Year { get; set; }
    public string ChangeType { get; set; } = "";
    public decimal DaysDelta { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public int? LeaveRequestId { get; set; }
    public string Reason { get; set; } = "";
    public string? ChangedByUsername { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class LeaveRequestVm
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public string? EmployeeName { get; set; }
    public string? DepartmentName { get; set; }
    public string StaffGroup { get; set; } = "";
    public int? LeaveTypeId { get; set; }
    public string? LeaveTypeCode { get; set; }
    public string? LeaveTypeName { get; set; }
    public bool? IsPaid { get; set; }
    public bool? DeductsAnnualQuota { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal CalculatedDays { get; set; }
    public string Reason { get; set; } = "";
    public int? EvidenceFileId { get; set; }
    public string? EvidenceFileName { get; set; }
    public string Status { get; set; } = "";
    public int? CreatedByUserId { get; set; }
    public string? ReviewedByUsername { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class LeaveDayBreakdownVm
{
    public DateTime Date { get; set; }
    public bool Counted { get; set; }
    public string Note { get; set; } = "";
}

public class LeavePreviewVm
{
    public int EmployeeId { get; set; }
    public string StaffGroup { get; set; } = "";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal CalculatedDays { get; set; }
    public List<LeaveDayBreakdownVm> Breakdown { get; set; } = new();
}

public class ComprehensiveReportVm
{
    public DateTime FromDate { get; set; }
    public DateTime ToDate { get; set; }
    public int Year { get; set; }
    public List<AttendanceEmployeeReportRowVm> AttendanceByEmployee { get; set; } = new();
    public List<DepartmentSummaryReportRowVm> ByDepartment { get; set; } = new();
    public List<LecturerTeachingReportRowVm> LecturerTeaching { get; set; } = new();
    public List<LeaveEmployeeReportRowVm> LeaveSummary { get; set; } = new();
    public int PendingLeaveRequestsCount { get; set; }
    public int PendingMakeupSchedulesCount { get; set; }
    public int PendingTeachingSchedulesCount { get; set; }
}

public class AttendanceEmployeeReportRowVm
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public string PositionName { get; set; } = "";
    public string StaffGroup { get; set; } = "";
    public int TotalSessionsOrDays { get; set; }
    public int CompletedCount { get; set; }
    public int MissingCheckoutCount { get; set; }
    public int LateCount { get; set; }
    public int TotalLateMinutes { get; set; }
    public int EarlyLeaveCount { get; set; }
    public int TotalEarlyLeaveMinutes { get; set; }
    public int TotalWorkedMinutes { get; set; }
    public int ExceptionCount { get; set; }
}

public class DepartmentSummaryReportRowVm
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = "";
    public int ActiveEmployees { get; set; }
    public int LecturerCount { get; set; }
    public int SupportStaffCount { get; set; }
    public int TotalAttendanceRecords { get; set; }
    public int TotalLateCount { get; set; }
    public decimal TotalAnnualLeaveUsedDays { get; set; }
    public decimal TotalUnpaidLeaveDays { get; set; }
    public int PendingRequestsCount { get; set; }
}

public class LecturerTeachingReportRowVm
{
    public int LecturerId { get; set; }
    public string LecturerName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public int ApprovedOriginalSessions { get; set; }
    public int ReplacedByMakeupSessions { get; set; }
    public int ApprovedMakeupSessions { get; set; }
    public int EffectiveRequiredSessions { get; set; }
    public int AttendedSessions { get; set; }
    public int LeaveCoveredSessions { get; set; }
    public int PendingMakeupCount { get; set; }
    public int RejectedMakeupCount { get; set; }
}

public class LeaveEmployeeReportRowVm
{
    public int EmployeeId { get; set; }
    public string FullName { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public string StaffGroup { get; set; } = "";
    public decimal AnnualEntitledDays { get; set; }
    public decimal AnnualUsedDays { get; set; }
    public decimal AnnualPendingDays { get; set; }
    public decimal AnnualRemainingDays { get; set; }
    public decimal StatutoryPaidDays { get; set; }
    public decimal UnpaidLeaveDays { get; set; }
    public decimal OtherPolicyDays { get; set; }
    public int PendingRequestCount { get; set; }
}

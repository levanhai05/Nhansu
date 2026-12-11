namespace QLNhanSu.DTOs.Reports
{
    public class ReportQueryDto
    {
        public int? Year { get; set; }
        public int? Month { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? DepartmentId { get; set; }
        public int? EmployeeId { get; set; }
        public string? StaffGroup { get; set; }
    }

    public class AttendanceEmployeeReportRow
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string PositionName { get; set; } = string.Empty;
        public string StaffGroup { get; set; } = string.Empty;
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

    public class DepartmentSummaryReportRow
    {
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
        public int ActiveEmployees { get; set; }
        public int LecturerCount { get; set; }
        public int SupportStaffCount { get; set; }
        public int TotalAttendanceRecords { get; set; }
        public int TotalLateCount { get; set; }
        public decimal TotalAnnualLeaveUsedDays { get; set; }
        public decimal TotalUnpaidLeaveDays { get; set; }
        public int PendingRequestsCount { get; set; }
    }

    public class LecturerTeachingReportRow
    {
        public int LecturerId { get; set; }
        public string LecturerName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public int ApprovedOriginalSessions { get; set; }
        public int ReplacedByMakeupSessions { get; set; }
        public int ApprovedMakeupSessions { get; set; }
        public int EffectiveRequiredSessions { get; set; }
        public int AttendedSessions { get; set; }
        public int LeaveCoveredSessions { get; set; }
        public int PendingMakeupCount { get; set; }
        public int RejectedMakeupCount { get; set; }
    }

    public class LeaveEmployeeReportRow
    {
        public int EmployeeId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public string StaffGroup { get; set; } = string.Empty;
        public decimal AnnualEntitledDays { get; set; }
        public decimal AnnualUsedDays { get; set; }
        public decimal AnnualPendingDays { get; set; }
        public decimal AnnualRemainingDays { get; set; }
        public decimal StatutoryPaidDays { get; set; }
        public decimal UnpaidLeaveDays { get; set; }
        public decimal OtherPolicyDays { get; set; }
        public int PendingRequestCount { get; set; }
    }

    public class ComprehensiveReportDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public int Year { get; set; }
        public List<AttendanceEmployeeReportRow> AttendanceByEmployee { get; set; } = new();
        public List<DepartmentSummaryReportRow> ByDepartment { get; set; } = new();
        public List<LecturerTeachingReportRow> LecturerTeaching { get; set; } = new();
        public List<LeaveEmployeeReportRow> LeaveSummary { get; set; } = new();
        public int PendingLeaveRequestsCount { get; set; }
        public int PendingMakeupSchedulesCount { get; set; }
        public int PendingTeachingSchedulesCount { get; set; }
    }
}

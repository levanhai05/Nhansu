using System.ComponentModel.DataAnnotations;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.DTOs
{
    public class LeaveTypeConfigDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public bool DeductsAnnualQuota { get; set; }
        public bool RequiresEvidence { get; set; }
        public int? MaxDaysPerRequest { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
    }

    public class LeaveTypeUpdateDto
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;
        public bool IsPaid { get; set; }
        public bool DeductsAnnualQuota { get; set; }
        public bool RequiresEvidence { get; set; }
        [Range(0, 365)]
        public int? MaxDaysPerRequest { get; set; }
        [MaxLength(500)]
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class LeavePolicyConfigDto
    {
        public int Id { get; set; }
        public string StaffGroup { get; set; } = string.Empty;
        public decimal BaseAnnualDays { get; set; }
        public int SeniorityStepYears { get; set; }
        public decimal SeniorityBonusDays { get; set; }
        public bool ProrateNewHires { get; set; }
        public decimal MaxCarryOverDays { get; set; }
        public bool IsActive { get; set; }
        public string? Note { get; set; }
    }

    public class LeavePolicyUpdateDto
    {
        [Range(0, 60)]
        public decimal BaseAnnualDays { get; set; }
        [Range(1, 30)]
        public int SeniorityStepYears { get; set; } = 5;
        [Range(0, 10)]
        public decimal SeniorityBonusDays { get; set; } = 1;
        public bool ProrateNewHires { get; set; } = true;
        [Range(0, 30)]
        public decimal MaxCarryOverDays { get; set; }
        public bool IsActive { get; set; } = true;
        [MaxLength(500)]
        public string? Note { get; set; }
    }

    public class LeaveBalanceDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string StaffGroup { get; set; } = string.Empty;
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

    public class LeaveBalanceAdjustDto
    {
        [Range(1, int.MaxValue)]
        public int EmployeeId { get; set; }
        [Range(2000, 2100)]
        public int Year { get; set; }
        [Range(-60, 60)]
        public decimal DaysDelta { get; set; }
        [Required, MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }

    public class LeaveBalanceHistoryDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int Year { get; set; }
        public string ChangeType { get; set; } = string.Empty;
        public decimal DaysDelta { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }
        public int? LeaveRequestId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? ChangedByUserId { get; set; }
        public string? ChangedByUsername { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class LeaveDayBreakdownItem
    {
        public DateTime Date { get; set; }
        public bool Counted { get; set; }
        public string Note { get; set; } = string.Empty;
    }

    public class LeavePreviewDto
    {
        public int EmployeeId { get; set; }
        public string StaffGroup { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal CalculatedDays { get; set; }
        public List<LeaveDayBreakdownItem> Breakdown { get; set; } = new();
    }

    /// <summary>Thông tin đơn xin nghỉ phép trả về cho client.</summary>
    public class LeaveRequestDto
    {
        public int Id { get; set; }
        public int EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string? DepartmentName { get; set; }
        public string StaffGroup { get; set; } = string.Empty;
        public int? LeaveTypeId { get; set; }
        public string? LeaveTypeCode { get; set; }
        public string? LeaveTypeName { get; set; }
        public bool? IsPaid { get; set; }
        public bool? DeductsAnnualQuota { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal CalculatedDays { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? EvidenceFileId { get; set; }
        public string? EvidenceFileName { get; set; }
        public string Status { get; set; } = string.Empty;
        public int? CreatedByUserId { get; set; }
        public int? ReviewedByUserId { get; set; }
        public string? ReviewedByUsername { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>Dữ liệu đầu vào để nhân viên gửi đơn xin nghỉ phép.</summary>
    public class LeaveRequestCreateDto
    {
        public int EmployeeId { get; set; }

        public int? LeaveTypeId { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        public int? EvidenceFileId { get; set; }
    }

    /// <summary>Dữ liệu đầu vào để HR/Admin duyệt hoặc từ chối đơn xin nghỉ phép.</summary>
    public class LeaveRequestUpdateStatusDto
    {
        [Required]
        [RegularExpression("^(Approved|Rejected)$", ErrorMessage = "Status chỉ nhận giá trị Approved hoặc Rejected.")]
        public string Status { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? RejectionReason { get; set; }
    }

    public class LeaveRequestQueryDto : PaginationParameters
    {
        public int? EmployeeId { get; set; }
        public int? DepartmentId { get; set; }
        public int? LeaveTypeId { get; set; }
        public string? Status { get; set; }
        public string? StaffGroup { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
    }
}

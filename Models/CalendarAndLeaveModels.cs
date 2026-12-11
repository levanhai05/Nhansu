using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    /// <summary>Ngày lễ, ngày nghỉ nhà trường, ngày nghỉ bù và ngày học/làm việc đặc biệt theo năm.</summary>
    public class SchoolCalendarEvent
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Range(2000, 2100)]
        public int Year { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>PublicHoliday, SchoolHoliday, CompensatoryLeave, SpecialWorkday.</summary>
        [Required]
        [MaxLength(30)]
        public string EventType { get; set; } = "PublicHoliday";

        /// <summary>Có hưởng lương hay không (với ngày nghỉ lễ/nghỉ trường).</summary>
        public bool IsPaid { get; set; } = true;

        /// <summary>Áp dụng cho nhóm: All, Lecturer, SupportStaff.</summary>
        [Required]
        [MaxLength(20)]
        public string AppliesToGroup { get; set; } = "All";

        [MaxLength(500)]
        public string? Note { get; set; }

        public bool IsActive { get; set; } = true;
        public int? CreatedByUserId { get; set; }
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }

    /// <summary>Cấu hình loại nghỉ phép (phép năm, việc riêng hưởng lương, không lương, chế độ khác).</summary>
    public class LeaveTypeConfig
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(40)]
        public string Code { get; set; } = string.Empty; // AnnualPaid, StatutoryPaid, Unpaid, OtherPolicy

        [Required]
        [MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        public bool IsPaid { get; set; } = true;

        /// <summary>True nếu trừ vào hạn mức phép năm (chỉ áp dụng cho phép năm).</summary>
        public bool DeductsAnnualQuota { get; set; } = false;

        public bool RequiresEvidence { get; set; } = false;

        [Range(0, 365)]
        public int? MaxDaysPerRequest { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;
    }

    /// <summary>Chính sách hạn mức phép năm theo nhóm nhân sự (theo Bộ luật Lao động 2019 và quy chế trường tư thục).</summary>
    public class LeavePolicyConfig
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string StaffGroup { get; set; } = "SupportStaff"; // Lecturer, SupportStaff

        public decimal BaseAnnualDays { get; set; } = 12m;
        public int SeniorityStepYears { get; set; } = 5;
        public decimal SeniorityBonusDays { get; set; } = 1m;
        public bool ProrateNewHires { get; set; } = true;
        public decimal MaxCarryOverDays { get; set; } = 0m;
        public bool IsActive { get; set; } = true;

        [MaxLength(500)]
        public string? Note { get; set; }
    }

    /// <summary>Số dư phép năm của từng nhân viên theo năm dương lịch.</summary>
    public class LeaveBalance
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public int Year { get; set; }

        public decimal BaseEntitledDays { get; set; }
        public decimal SeniorityDays { get; set; }
        public decimal CarriedOverDays { get; set; }
        public decimal AdjustedDays { get; set; }
        public decimal UsedDays { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public decimal TotalEntitledDays => BaseEntitledDays + SeniorityDays + CarriedOverDays + AdjustedDays;

        [NotMapped]
        public decimal RemainingDays => TotalEntitledDays - UsedDays;
    }

    /// <summary>Lịch sử cộng, trừ và điều chỉnh hạn mức phép của nhân viên.</summary>
    public class LeaveBalanceHistory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        public int Year { get; set; }

        [Required]
        [MaxLength(40)]
        public string ChangeType { get; set; } = string.Empty; // Init, ApproveLeave, ManualAdd, ManualDeduct, SenioritySync, CarryOver

        public decimal DaysDelta { get; set; }
        public decimal BalanceBefore { get; set; }
        public decimal BalanceAfter { get; set; }

        public int? LeaveRequestId { get; set; }
        public LeaveRequest? LeaveRequest { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        public int? ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}

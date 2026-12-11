using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    // Entity - Đơn xin nghỉ phép
    public class LeaveRequest
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";          // Pending, Approved, Rejected, Cancelled

        public int? LeaveTypeId { get; set; }
        public LeaveTypeConfig? LeaveType { get; set; }

        /// <summary>Số ngày nghỉ thực tế được hệ thống tính theo lịch nhóm nhân sự và ngày lễ.</summary>
        public decimal CalculatedDays { get; set; }

        public int? EvidenceFileId { get; set; }
        public StoredFile? EvidenceFile { get; set; }

        public int? CreatedByUserId { get; set; }
        public int? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }

        [MaxLength(500)]
        public string? RejectionReason { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}

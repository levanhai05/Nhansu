using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    /// <summary>Lịch dạy bù tách biệt hoàn toàn với lịch dạy gốc, luôn liên kết tới lịch dạy gốc.</summary>
    public class MakeupSchedule
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int LecturerId { get; set; }
        public Employee? Lecturer { get; set; }

        [Required]
        public int OriginalScheduleId { get; set; }
        public TeachingSchedule? OriginalSchedule { get; set; }

        /// <summary>Ngày dạy gốc được thay thế.</summary>
        public DateTime OriginalDate { get; set; }

        /// <summary>Ngày dạy bù.</summary>
        public DateTime MakeupDate { get; set; }

        [Range(1, 20)]
        public int StartPeriod { get; set; }

        [Range(1, 20)]
        public int EndPeriod { get; set; }

        [Required]
        [MaxLength(150)]
        public string SubjectName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ClassName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;

        [Required]
        public int CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }

        public int? ApprovedByUserId { get; set; }
        public User? ApprovedByUser { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }

        /// <summary>Trạng thái: Pending, Approved, Rejected, Cancelled.</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        [MaxLength(500)]
        public string? RejectionReason { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }

        public ICollection<MakeupScheduleHistory> Histories { get; set; } = new List<MakeupScheduleHistory>();
    }

    public class MakeupScheduleHistory
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int MakeupScheduleId { get; set; }
        public MakeupSchedule? MakeupSchedule { get; set; }

        [Required]
        [MaxLength(50)]
        public string Action { get; set; } = string.Empty; // Created, Updated, Approved, Rejected, Cancelled

        [MaxLength(20)]
        public string? OldStatus { get; set; }

        [MaxLength(20)]
        public string? NewStatus { get; set; }

        [MaxLength(500)]
        public string? Detail { get; set; }

        [Required]
        public int ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }

        public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    }
}

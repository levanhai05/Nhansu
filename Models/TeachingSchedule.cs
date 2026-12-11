using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    /// <summary>Lịch giảng dạy gốc của giảng viên.</summary>
    public class TeachingSchedule
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Required]
        public int LecturerId { get; set; }
        public Employee? Lecturer { get; set; }

        [Required]
        [MaxLength(150)]
        public string SubjectName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string ClassName { get; set; } = string.Empty;

        /// <summary>Ngày giảng dạy (theo ngày Việt Nam).</summary>
        public DateTime TeachingDate { get; set; }

        [Range(1, 20)]
        public int StartPeriod { get; set; }

        [Range(1, 20)]
        public int EndPeriod { get; set; }

        [Required]
        [MaxLength(50)]
        public string RoomName { get; set; } = string.Empty;

        [Required]
        public int AssignedByUserId { get; set; }
        public User? AssignedByUser { get; set; }

        public int? ApprovedByUserId { get; set; }
        public User? ApprovedByUser { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }

        /// <summary>Trạng thái lịch dạy: Pending, Approved, Cancelled.</summary>
        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        [MaxLength(500)]
        public string? Note { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAtUtc { get; set; }

        public ICollection<MakeupSchedule> MakeupSchedules { get; set; } = new List<MakeupSchedule>();
    }
}

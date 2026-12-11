using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QLNhanSu.Models
{
    /// <summary>Cấu hình khung giờ chuẩn cho từng tiết học (Tiết 1..15).</summary>
    public class ClassPeriodConfig
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Range(1, 20)]
        public int PeriodNumber { get; set; }

        [Required]
        [MaxLength(50)]
        public string Label { get; set; } = string.Empty;

        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        [Range(0, 60)]
        public int GraceMinutes { get; set; } = 10;

        public bool IsActive { get; set; } = true;
    }
}

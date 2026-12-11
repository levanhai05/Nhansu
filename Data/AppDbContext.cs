using Microsoft.EntityFrameworkCore;
using QLNhanSu.Models;

namespace QLNhanSu.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options) { }

        public DbSet<User> Users => Set<User>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Position> Positions => Set<Position>();
        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Contract> Contracts => Set<Contract>();
        public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
        public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
        public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
        public DbSet<WorkShift> WorkShifts => Set<WorkShift>();
        public DbSet<EmployeeShiftAssignment> EmployeeShiftAssignments => Set<EmployeeShiftAssignment>();

        // Các bảng mới cho lịch dạy, dạy bù, xác thực mạng trường, lịch nhà trường & nghỉ phép hoàn chỉnh
        public DbSet<ClassPeriodConfig> ClassPeriodConfigs => Set<ClassPeriodConfig>();
        public DbSet<TeachingSchedule> TeachingSchedules => Set<TeachingSchedule>();
        public DbSet<MakeupSchedule> MakeupSchedules => Set<MakeupSchedule>();
        public DbSet<MakeupScheduleHistory> MakeupScheduleHistories => Set<MakeupScheduleHistory>();
        public DbSet<SchoolNetworkConfig> SchoolNetworkConfigs => Set<SchoolNetworkConfig>();
        public DbSet<RadiusNetworkSession> RadiusNetworkSessions => Set<RadiusNetworkSession>();
        public DbSet<AttendanceAuditLog> AttendanceAuditLogs => Set<AttendanceAuditLog>();
        public DbSet<SchoolCalendarEvent> SchoolCalendarEvents => Set<SchoolCalendarEvent>();
        public DbSet<LeaveTypeConfig> LeaveTypeConfigs => Set<LeaveTypeConfig>();
        public DbSet<LeavePolicyConfig> LeavePolicyConfigs => Set<LeavePolicyConfig>();
        public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
        public DbSet<LeaveBalanceHistory> LeaveBalanceHistories => Set<LeaveBalanceHistory>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AttendanceRecord>(entity =>
            {
                entity.ToTable("AttendanceRecords");

                entity.HasKey(x => x.Id);

                entity.Property(x => x.WorkDate)
                    .HasColumnType("date");

                entity.Property(x => x.CheckInUtc)
                    .HasColumnType("datetime2");

                entity.Property(x => x.CheckOutUtc)
                    .HasColumnType("datetime2");

                entity.Property(x => x.Note)
                    .HasMaxLength(500);

                entity.Property(x => x.ShiftName).HasMaxLength(100);
                entity.Property(x => x.ShiftStartTime).HasColumnType("time");
                entity.Property(x => x.ShiftEndTime).HasColumnType("time");
                entity.Property(x => x.ShiftBreakStartTime).HasColumnType("time");
                entity.Property(x => x.ShiftBreakEndTime).HasColumnType("time");

                entity.Property(x => x.AttendanceType).HasMaxLength(30).HasDefaultValue("Daily");
                entity.Property(x => x.VerificationSource).HasMaxLength(50);
                entity.Property(x => x.VerificationDetail).HasMaxLength(300);

                // Filtered unique indexes: chống chấm công trùng cho cả nhân viên hỗ trợ (1 lần/ngày)
                // và giảng viên (1 lần/lịch dạy gốc hoặc 1 lần/lịch dạy bù trong ngày).
                entity.HasIndex(x => new { x.EmployeeId, x.WorkDate })
                    .IsUnique()
                    .HasDatabaseName("IX_AttendanceRecords_Employee_WorkDate_Daily")
                    .HasFilter("[TeachingScheduleId] IS NULL AND [MakeupScheduleId] IS NULL");

                entity.HasIndex(x => new { x.EmployeeId, x.TeachingScheduleId })
                    .IsUnique()
                    .HasDatabaseName("IX_AttendanceRecords_Employee_TeachingSchedule")
                    .HasFilter("[TeachingScheduleId] IS NOT NULL");

                entity.HasIndex(x => new { x.EmployeeId, x.MakeupScheduleId })
                    .IsUnique()
                    .HasDatabaseName("IX_AttendanceRecords_Employee_MakeupSchedule")
                    .HasFilter("[MakeupScheduleId] IS NOT NULL");

                entity.HasOne(x => x.Employee)
                    .WithMany()
                    .HasForeignKey(x => x.EmployeeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.TeachingSchedule)
                    .WithMany()
                    .HasForeignKey(x => x.TeachingScheduleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.MakeupSchedule)
                    .WithMany()
                    .HasForeignKey(x => x.MakeupScheduleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.NetworkConfig)
                    .WithMany()
                    .HasForeignKey(x => x.NetworkConfigId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // Cấu hình ca làm việc
            modelBuilder.Entity<WorkShift>(entity =>
            {
                entity.ToTable("WorkShifts");
                entity.HasKey(x => x.Id);

                entity.Property(x => x.Name)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.StartTime).HasColumnType("time");
                entity.Property(x => x.EndTime).HasColumnType("time");
                entity.Property(x => x.BreakStartTime).HasColumnType("time");
                entity.Property(x => x.BreakEndTime).HasColumnType("time");
            });

            // Cấu hình lịch sử phân ca nhân viên
            modelBuilder.Entity<EmployeeShiftAssignment>(entity =>
            {
                entity.ToTable("EmployeeShiftAssignments");
                entity.HasKey(x => x.Id);

                entity.Property(x => x.EffectiveFrom).HasColumnType("date");
                entity.Property(x => x.EffectiveTo).HasColumnType("date");

                entity.HasOne(x => x.Employee)
                    .WithMany(x => x.ShiftAssignments)
                    .HasForeignKey(x => x.EmployeeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.WorkShift)
                    .WithMany(x => x.Assignments)
                    .HasForeignKey(x => x.WorkShiftId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(x => new { x.EmployeeId, x.EffectiveFrom });
            });

            // Cấu hình tiết học chuẩn
            modelBuilder.Entity<ClassPeriodConfig>(entity =>
            {
                entity.ToTable("ClassPeriodConfigs");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.PeriodNumber).IsUnique();
                entity.Property(x => x.StartTime).HasColumnType("time");
                entity.Property(x => x.EndTime).HasColumnType("time");
            });

            // Lịch giảng dạy gốc
            modelBuilder.Entity<TeachingSchedule>(entity =>
            {
                entity.ToTable("TeachingSchedules");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.TeachingDate).HasColumnType("date");

                entity.HasIndex(x => new { x.LecturerId, x.TeachingDate });
                entity.HasIndex(x => new { x.RoomName, x.TeachingDate });

                entity.HasOne(x => x.Lecturer)
                    .WithMany(e => e.TeachingSchedules)
                    .HasForeignKey(x => x.LecturerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.AssignedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.AssignedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ApprovedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Lịch dạy bù
            modelBuilder.Entity<MakeupSchedule>(entity =>
            {
                entity.ToTable("MakeupSchedules");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.OriginalDate).HasColumnType("date");
                entity.Property(x => x.MakeupDate).HasColumnType("date");

                entity.HasIndex(x => new { x.LecturerId, x.MakeupDate });
                entity.HasIndex(x => new { x.RoomName, x.MakeupDate });
                entity.HasIndex(x => x.OriginalScheduleId);

                entity.HasOne(x => x.Lecturer)
                    .WithMany(e => e.MakeupSchedules)
                    .HasForeignKey(x => x.LecturerId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.OriginalSchedule)
                    .WithMany(s => s.MakeupSchedules)
                    .HasForeignKey(x => x.OriginalScheduleId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.CreatedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.CreatedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.ApprovedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ApprovedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<MakeupScheduleHistory>(entity =>
            {
                entity.ToTable("MakeupScheduleHistories");
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.MakeupSchedule)
                    .WithMany(m => m.Histories)
                    .HasForeignKey(x => x.MakeupScheduleId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SchoolNetworkConfig>(entity =>
            {
                entity.ToTable("SchoolNetworkConfigs");
                entity.HasKey(x => x.Id);
            });

            modelBuilder.Entity<RadiusNetworkSession>(entity =>
            {
                entity.ToTable("RadiusNetworkSessions");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.SessionTokenHash).IsUnique();

                entity.HasOne(x => x.NetworkConfig)
                    .WithMany()
                    .HasForeignKey(x => x.NetworkConfigId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.Employee)
                    .WithMany()
                    .HasForeignKey(x => x.EmployeeId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(x => x.User)
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<AttendanceAuditLog>(entity =>
            {
                entity.ToTable("AttendanceAuditLogs");
                entity.HasKey(x => x.Id);

                entity.HasOne(x => x.AttendanceRecord)
                    .WithMany(a => a.AuditLogs)
                    .HasForeignKey(x => x.AttendanceRecordId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(x => x.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SchoolCalendarEvent>(entity =>
            {
                entity.ToTable("SchoolCalendarEvents");
                entity.HasKey(x => x.Id);
                entity.Property(x => x.StartDate).HasColumnType("date");
                entity.Property(x => x.EndDate).HasColumnType("date");
                entity.HasIndex(x => new { x.Year, x.StartDate, x.EndDate });
            });

            modelBuilder.Entity<LeaveTypeConfig>(entity =>
            {
                entity.ToTable("LeaveTypeConfigs");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.Code).IsUnique();
            });

            modelBuilder.Entity<LeavePolicyConfig>(entity =>
            {
                entity.ToTable("LeavePolicyConfigs");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => x.StaffGroup).IsUnique();
                entity.Property(x => x.BaseAnnualDays).HasPrecision(6, 2);
                entity.Property(x => x.SeniorityBonusDays).HasPrecision(6, 2);
                entity.Property(x => x.MaxCarryOverDays).HasPrecision(6, 2);
            });

            modelBuilder.Entity<LeaveRequest>(entity =>
            {
                entity.Property(x => x.CalculatedDays).HasPrecision(6, 2);

                entity.HasOne(x => x.LeaveType)
                    .WithMany()
                    .HasForeignKey(x => x.LeaveTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.EvidenceFile)
                    .WithMany()
                    .HasForeignKey(x => x.EvidenceFileId)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<LeaveBalance>(entity =>
            {
                entity.ToTable("LeaveBalances");
                entity.HasKey(x => x.Id);
                entity.HasIndex(x => new { x.EmployeeId, x.Year }).IsUnique();

                entity.Property(x => x.BaseEntitledDays).HasPrecision(6, 2);
                entity.Property(x => x.SeniorityDays).HasPrecision(6, 2);
                entity.Property(x => x.CarriedOverDays).HasPrecision(6, 2);
                entity.Property(x => x.AdjustedDays).HasPrecision(6, 2);
                entity.Property(x => x.UsedDays).HasPrecision(6, 2);

                entity.HasOne(x => x.Employee)
                    .WithMany(e => e.LeaveBalances)
                    .HasForeignKey(x => x.EmployeeId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LeaveBalanceHistory>(entity =>
            {
                entity.ToTable("LeaveBalanceHistories");
                entity.HasKey(x => x.Id);

                entity.Property(x => x.DaysDelta).HasPrecision(6, 2);
                entity.Property(x => x.BalanceBefore).HasPrecision(6, 2);
                entity.Property(x => x.BalanceAfter).HasPrecision(6, 2);

                entity.HasOne(x => x.Employee)
                    .WithMany()
                    .HasForeignKey(x => x.EmployeeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(x => x.LeaveRequest)
                    .WithMany()
                    .HasForeignKey(x => x.LeaveRequestId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(x => x.ChangedByUser)
                    .WithMany()
                    .HasForeignKey(x => x.ChangedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Unique Index - Không cho phép trùng tài khoản
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username).IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email).IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.RefreshTokenHash).IsUnique();

            // Cấu hình độ chính xác của tiền lương
            modelBuilder.Entity<Position>()
                .Property(p => p.BaseSalary)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Contract>()
                .Property(c => c.Salary)
                .HasPrecision(18, 2);

            // Liên kết User với Employee
            modelBuilder.Entity<Employee>()
                .Property(e => e.StaffGroup)
                .HasMaxLength(20)
                .HasDefaultValue("SupportStaff");

            modelBuilder.Entity<Employee>()
                .HasOne(e => e.User)
                .WithOne(u => u.Employee)
                .HasForeignKey<Employee>(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Liên kết quyền sở hữu file
            modelBuilder.Entity<StoredFile>()
                .HasOne(f => f.OwnerUser)
                .WithMany()
                .HasForeignKey(f => f.OwnerUserId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<User>()
                .HasOne(u => u.AvatarFile)
                .WithMany()
                .HasForeignKey(u => u.AvatarFileId)
                .OnDelete(DeleteBehavior.Restrict);

            // Không cho xoá phòng ban khi còn nhân viên
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Department)
                .WithMany(d => d.Employees)
                .HasForeignKey(e => e.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Không cho xoá chức vụ khi còn nhân viên
            modelBuilder.Entity<Employee>()
                .HasOne(e => e.Position)
                .WithMany(p => p.Employees)
                .HasForeignKey(e => e.PositionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed Khoa/Phòng ban mẫu
            modelBuilder.Entity<Department>().HasData(
                new Department
                {
                    Id = 1,
                    Name = "Khoa Công nghệ thông tin",
                    Description = "Đào tạo ngành CNTT"
                },
                new Department
                {
                    Id = 2,
                    Name = "Phòng Tổ chức - Nhân sự",
                    Description = "Quản lý nhân sự toàn trường"
                },
                new Department
                {
                    Id = 3,
                    Name = "Phòng Đào tạo",
                    Description = "Quản lý chương trình đào tạo"
                }
            );

            // Seed Chức vụ mẫu
            modelBuilder.Entity<Position>().HasData(
                new Position
                {
                    Id = 1,
                    Name = "Giảng viên",
                    BaseSalary = 12_000_000
                },
                new Position
                {
                    Id = 2,
                    Name = "Trưởng khoa",
                    BaseSalary = 20_000_000
                },
                new Position
                {
                    Id = 3,
                    Name = "Chuyên viên nhân sự",
                    BaseSalary = 10_000_000
                }
            );

            // Seed Nhân viên mẫu
            modelBuilder.Entity<Employee>().HasData(
                new Employee
                {
                    Id = 1,
                    FullName = "Nguyễn Văn An",
                    DateOfBirth = new DateTime(1985, 5, 20),
                    Gender = "Nam",
                    Email = "an.nguyen@donga.edu.vn",
                    Phone = "0905123456",
                    Address = "Đà Nẵng",
                    HireDate = new DateTime(2015, 9, 1),
                    IsActive = true,
                    DepartmentId = 1,
                    PositionId = 2,
                    StaffGroup = "SupportStaff"
                },
                new Employee
                {
                    Id = 2,
                    FullName = "Trần Thị Bích",
                    DateOfBirth = new DateTime(1992, 3, 15),
                    Gender = "Nữ",
                    Email = "bich.tran@donga.edu.vn",
                    Phone = "0905654321",
                    Address = "Đà Nẵng",
                    HireDate = new DateTime(2020, 2, 10),
                    IsActive = true,
                    DepartmentId = 2,
                    PositionId = 3,
                    StaffGroup = "SupportStaff"
                }
            );

            // Seed khung giờ tiết học chuẩn (Tiết 1..12)
            modelBuilder.Entity<ClassPeriodConfig>().HasData(
                new ClassPeriodConfig { Id = 1, PeriodNumber = 1, Label = "Tiết 1", StartTime = new TimeSpan(7, 0, 0), EndTime = new TimeSpan(7, 50, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 2, PeriodNumber = 2, Label = "Tiết 2", StartTime = new TimeSpan(7, 55, 0), EndTime = new TimeSpan(8, 45, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 3, PeriodNumber = 3, Label = "Tiết 3", StartTime = new TimeSpan(8, 50, 0), EndTime = new TimeSpan(9, 40, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 4, PeriodNumber = 4, Label = "Tiết 4", StartTime = new TimeSpan(9, 50, 0), EndTime = new TimeSpan(10, 40, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 5, PeriodNumber = 5, Label = "Tiết 5", StartTime = new TimeSpan(10, 45, 0), EndTime = new TimeSpan(11, 35, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 6, PeriodNumber = 6, Label = "Tiết 6", StartTime = new TimeSpan(13, 0, 0), EndTime = new TimeSpan(13, 50, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 7, PeriodNumber = 7, Label = "Tiết 7", StartTime = new TimeSpan(13, 55, 0), EndTime = new TimeSpan(14, 45, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 8, PeriodNumber = 8, Label = "Tiết 8", StartTime = new TimeSpan(14, 50, 0), EndTime = new TimeSpan(15, 40, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 9, PeriodNumber = 9, Label = "Tiết 9", StartTime = new TimeSpan(15, 50, 0), EndTime = new TimeSpan(16, 40, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 10, PeriodNumber = 10, Label = "Tiết 10", StartTime = new TimeSpan(16, 45, 0), EndTime = new TimeSpan(17, 35, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 11, PeriodNumber = 11, Label = "Tiết 11", StartTime = new TimeSpan(18, 0, 0), EndTime = new TimeSpan(18, 50, 0), GraceMinutes = 10, IsActive = true },
                new ClassPeriodConfig { Id = 12, PeriodNumber = 12, Label = "Tiết 12", StartTime = new TimeSpan(18, 55, 0), EndTime = new TimeSpan(19, 45, 0), GraceMinutes = 10, IsActive = true }
            );

            // Seed 4 loại nghỉ phép chuẩn
            modelBuilder.Entity<LeaveTypeConfig>().HasData(
                new LeaveTypeConfig
                {
                    Id = 1,
                    Code = "AnnualPaid",
                    Name = "Nghỉ phép năm có lương",
                    IsPaid = true,
                    DeductsAnnualQuota = true,
                    RequiresEvidence = false,
                    MaxDaysPerRequest = null,
                    Description = "Nghỉ phép hằng năm theo Bộ luật Lao động 2019 (trừ vào hạn mức phép năm).",
                    IsActive = true
                },
                new LeaveTypeConfig
                {
                    Id = 2,
                    Code = "StatutoryPaid",
                    Name = "Nghỉ việc riêng hưởng lương theo quy định",
                    IsPaid = true,
                    DeductsAnnualQuota = false,
                    RequiresEvidence = true,
                    MaxDaysPerRequest = 3,
                    Description = "Kết hôn, con kết hôn, tang chế theo Điều 115 Bộ luật Lao động 2019 (không trừ phép năm).",
                    IsActive = true
                },
                new LeaveTypeConfig
                {
                    Id = 3,
                    Code = "Unpaid",
                    Name = "Nghỉ không hưởng lương",
                    IsPaid = false,
                    DeductsAnnualQuota = false,
                    RequiresEvidence = false,
                    MaxDaysPerRequest = null,
                    Description = "Nghỉ không hưởng lương theo thỏa thuận (quản lý riêng, không trừ phép năm).",
                    IsActive = true
                },
                new LeaveTypeConfig
                {
                    Id = 4,
                    Code = "OtherPolicy",
                    Name = "Nghỉ theo chế độ khác của nhà trường",
                    IsPaid = true,
                    DeductsAnnualQuota = false,
                    RequiresEvidence = true,
                    MaxDaysPerRequest = null,
                    Description = "Chế độ riêng theo quy chế trường tư thục / BHXH (không gộp vào phép năm).",
                    IsActive = true
                }
            );

            // Seed chính sách phép năm mặc định theo nhóm nhân sự
            modelBuilder.Entity<LeavePolicyConfig>().HasData(
                new LeavePolicyConfig
                {
                    Id = 1,
                    StaffGroup = "Lecturer",
                    BaseAnnualDays = 12m,
                    SeniorityStepYears = 5,
                    SeniorityBonusDays = 1m,
                    ProrateNewHires = true,
                    MaxCarryOverDays = 0m,
                    IsActive = true,
                    Note = "Áp dụng Bộ luật Lao động 2019 (Điều 113, 114) và quy chế trường tư thục cho Giảng viên."
                },
                new LeavePolicyConfig
                {
                    Id = 2,
                    StaffGroup = "SupportStaff",
                    BaseAnnualDays = 12m,
                    SeniorityStepYears = 5,
                    SeniorityBonusDays = 1m,
                    ProrateNewHires = true,
                    MaxCarryOverDays = 0m,
                    IsActive = true,
                    Note = "Áp dụng Bộ luật Lao động 2019 (Điều 113, 114) cho Nhân viên hỗ trợ làm việc Thứ 2 - Thứ 7."
                }
            );
        }
    }
}

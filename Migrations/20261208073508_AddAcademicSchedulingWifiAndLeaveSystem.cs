using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QLNhanSu.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademicSchedulingWifiAndLeaveSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_EmployeeId_WorkDate",
                table: "AttendanceRecords");

            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedDays",
                table: "LeaveRequests",
                type: "decimal(6,2)",
                precision: 6,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "CreatedByUserId",
                table: "LeaveRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "EvidenceFileId",
                table: "LeaveRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeaveTypeId",
                table: "LeaveRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "LeaveRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewedAtUtc",
                table: "LeaveRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReviewedByUserId",
                table: "LeaveRequests",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StaffGroup",
                table: "Employees",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "SupportStaff");

            migrationBuilder.AddColumn<string>(
                name: "AttendanceType",
                table: "AttendanceRecords",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Daily");

            migrationBuilder.AddColumn<bool>(
                name: "IsException",
                table: "AttendanceRecords",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MakeupScheduleId",
                table: "AttendanceRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NetworkConfigId",
                table: "AttendanceRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeachingScheduleId",
                table: "AttendanceRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "AttendanceRecords",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedByUserId",
                table: "AttendanceRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationDetail",
                table: "AttendanceRecords",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationSource",
                table: "AttendanceRecords",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AttendanceAuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceRecordId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OldValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceAuditLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceAuditLogs_AttendanceRecords_AttendanceRecordId",
                        column: x => x.AttendanceRecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AttendanceAuditLogs_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassPeriodConfigs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    GraceMinutes = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassPeriodConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveBalanceHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DaysDelta = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    BalanceBefore = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    LeaveRequestId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveBalanceHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeaveBalanceHistories_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LeaveBalanceHistories_LeaveRequests_LeaveRequestId",
                        column: x => x.LeaveRequestId,
                        principalTable: "LeaveRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_LeaveBalanceHistories_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeaveBalances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    BaseEntitledDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    SeniorityDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    CarriedOverDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    AdjustedDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    UsedDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveBalances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LeaveBalances_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LeavePolicyConfigs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StaffGroup = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BaseAnnualDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    SeniorityStepYears = table.Column<int>(type: "int", nullable: false),
                    SeniorityBonusDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    ProrateNewHires = table.Column<bool>(type: "bit", nullable: false),
                    MaxCarryOverDays = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeavePolicyConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveTypeConfigs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    DeductsAnnualQuota = table.Column<bool>(type: "bit", nullable: false),
                    RequiresEvidence = table.Column<bool>(type: "bit", nullable: false),
                    MaxDaysPerRequest = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveTypeConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolCalendarEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Year = table.Column<int>(type: "int", nullable: false),
                    StartDate = table.Column<DateTime>(type: "date", nullable: false),
                    EndDate = table.Column<DateTime>(type: "date", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsPaid = table.Column<bool>(type: "bit", nullable: false),
                    AppliesToGroup = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolCalendarEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SchoolNetworkConfigs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SsidDisplay = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AllowedSubnets = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    VerificationMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SecretHash = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    SecretSalt = table.Column<byte[]>(type: "varbinary(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SchoolNetworkConfigs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TeachingSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TeachingDate = table.Column<DateTime>(type: "date", nullable: false),
                    StartPeriod = table.Column<int>(type: "int", nullable: false),
                    EndPeriod = table.Column<int>(type: "int", nullable: false),
                    RoomName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AssignedByUserId = table.Column<int>(type: "int", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TeachingSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TeachingSchedules_Employees_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeachingSchedules_Users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TeachingSchedules_Users_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RadiusNetworkSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EmployeeId = table.Column<int>(type: "int", nullable: true),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    NetworkConfigId = table.Column<int>(type: "int", nullable: false),
                    SessionTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ClientIp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    GatewayNode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsRevoked = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RadiusNetworkSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RadiusNetworkSessions_Employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RadiusNetworkSessions_SchoolNetworkConfigs_NetworkConfigId",
                        column: x => x.NetworkConfigId,
                        principalTable: "SchoolNetworkConfigs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RadiusNetworkSessions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "MakeupSchedules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LecturerId = table.Column<int>(type: "int", nullable: false),
                    OriginalScheduleId = table.Column<int>(type: "int", nullable: false),
                    OriginalDate = table.Column<DateTime>(type: "date", nullable: false),
                    MakeupDate = table.Column<DateTime>(type: "date", nullable: false),
                    StartPeriod = table.Column<int>(type: "int", nullable: false),
                    EndPeriod = table.Column<int>(type: "int", nullable: false),
                    SubjectName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ClassName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RoomName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedByUserId = table.Column<int>(type: "int", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RejectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MakeupSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MakeupSchedules_Employees_LecturerId",
                        column: x => x.LecturerId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MakeupSchedules_TeachingSchedules_OriginalScheduleId",
                        column: x => x.OriginalScheduleId,
                        principalTable: "TeachingSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MakeupSchedules_Users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MakeupSchedules_Users_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MakeupScheduleHistories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MakeupScheduleId = table.Column<int>(type: "int", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    OldStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MakeupScheduleHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MakeupScheduleHistories_MakeupSchedules_MakeupScheduleId",
                        column: x => x.MakeupScheduleId,
                        principalTable: "MakeupSchedules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MakeupScheduleHistories_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "ClassPeriodConfigs",
                columns: new[] { "Id", "EndTime", "GraceMinutes", "IsActive", "Label", "PeriodNumber", "StartTime" },
                values: new object[,]
                {
                    { 1, new TimeSpan(0, 7, 50, 0, 0), 10, true, "Tiết 1", 1, new TimeSpan(0, 7, 0, 0, 0) },
                    { 2, new TimeSpan(0, 8, 45, 0, 0), 10, true, "Tiết 2", 2, new TimeSpan(0, 7, 55, 0, 0) },
                    { 3, new TimeSpan(0, 9, 40, 0, 0), 10, true, "Tiết 3", 3, new TimeSpan(0, 8, 50, 0, 0) },
                    { 4, new TimeSpan(0, 10, 40, 0, 0), 10, true, "Tiết 4", 4, new TimeSpan(0, 9, 50, 0, 0) },
                    { 5, new TimeSpan(0, 11, 35, 0, 0), 10, true, "Tiết 5", 5, new TimeSpan(0, 10, 45, 0, 0) },
                    { 6, new TimeSpan(0, 13, 50, 0, 0), 10, true, "Tiết 6", 6, new TimeSpan(0, 13, 0, 0, 0) },
                    { 7, new TimeSpan(0, 14, 45, 0, 0), 10, true, "Tiết 7", 7, new TimeSpan(0, 13, 55, 0, 0) },
                    { 8, new TimeSpan(0, 15, 40, 0, 0), 10, true, "Tiết 8", 8, new TimeSpan(0, 14, 50, 0, 0) },
                    { 9, new TimeSpan(0, 16, 40, 0, 0), 10, true, "Tiết 9", 9, new TimeSpan(0, 15, 50, 0, 0) },
                    { 10, new TimeSpan(0, 17, 35, 0, 0), 10, true, "Tiết 10", 10, new TimeSpan(0, 16, 45, 0, 0) },
                    { 11, new TimeSpan(0, 18, 50, 0, 0), 10, true, "Tiết 11", 11, new TimeSpan(0, 18, 0, 0, 0) },
                    { 12, new TimeSpan(0, 19, 45, 0, 0), 10, true, "Tiết 12", 12, new TimeSpan(0, 18, 55, 0, 0) }
                });

            migrationBuilder.UpdateData(
                table: "Employees",
                keyColumn: "Id",
                keyValue: 1,
                column: "StaffGroup",
                value: "SupportStaff");

            migrationBuilder.UpdateData(
                table: "Employees",
                keyColumn: "Id",
                keyValue: 2,
                column: "StaffGroup",
                value: "SupportStaff");

            migrationBuilder.InsertData(
                table: "LeavePolicyConfigs",
                columns: new[] { "Id", "BaseAnnualDays", "IsActive", "MaxCarryOverDays", "Note", "ProrateNewHires", "SeniorityBonusDays", "SeniorityStepYears", "StaffGroup" },
                values: new object[,]
                {
                    { 1, 12m, true, 0m, "Áp dụng Bộ luật Lao động 2019 (Điều 113, 114) và quy chế trường tư thục cho Giảng viên.", true, 1m, 5, "Lecturer" },
                    { 2, 12m, true, 0m, "Áp dụng Bộ luật Lao động 2019 (Điều 113, 114) cho Nhân viên hỗ trợ làm việc Thứ 2 - Thứ 7.", true, 1m, 5, "SupportStaff" }
                });

            migrationBuilder.InsertData(
                table: "LeaveTypeConfigs",
                columns: new[] { "Id", "Code", "DeductsAnnualQuota", "Description", "IsActive", "IsPaid", "MaxDaysPerRequest", "Name", "RequiresEvidence" },
                values: new object[,]
                {
                    { 1, "AnnualPaid", true, "Nghỉ phép hằng năm theo Bộ luật Lao động 2019 (trừ vào hạn mức phép năm).", true, true, null, "Nghỉ phép năm có lương", false },
                    { 2, "StatutoryPaid", false, "Kết hôn, con kết hôn, tang chế theo Điều 115 Bộ luật Lao động 2019 (không trừ phép năm).", true, true, 3, "Nghỉ việc riêng hưởng lương theo quy định", true },
                    { 3, "Unpaid", false, "Nghỉ không hưởng lương theo thỏa thuận (quản lý riêng, không trừ phép năm).", true, false, null, "Nghỉ không hưởng lương", false },
                    { 4, "OtherPolicy", false, "Chế độ riêng theo quy chế trường tư thục / BHXH (không gộp vào phép năm).", true, true, null, "Nghỉ theo chế độ khác của nhà trường", true }
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_EvidenceFileId",
                table: "LeaveRequests",
                column: "EvidenceFileId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_LeaveTypeId",
                table: "LeaveRequests",
                column: "LeaveTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_Employee_MakeupSchedule",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "MakeupScheduleId" },
                unique: true,
                filter: "[MakeupScheduleId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_Employee_TeachingSchedule",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "TeachingScheduleId" },
                unique: true,
                filter: "[TeachingScheduleId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_Employee_WorkDate_Daily",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "WorkDate" },
                unique: true,
                filter: "[TeachingScheduleId] IS NULL AND [MakeupScheduleId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_MakeupScheduleId",
                table: "AttendanceRecords",
                column: "MakeupScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_NetworkConfigId",
                table: "AttendanceRecords",
                column: "NetworkConfigId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_TeachingScheduleId",
                table: "AttendanceRecords",
                column: "TeachingScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAuditLogs_AttendanceRecordId",
                table: "AttendanceAuditLogs",
                column: "AttendanceRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceAuditLogs_ChangedByUserId",
                table: "AttendanceAuditLogs",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassPeriodConfigs_PeriodNumber",
                table: "ClassPeriodConfigs",
                column: "PeriodNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceHistories_ChangedByUserId",
                table: "LeaveBalanceHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceHistories_EmployeeId",
                table: "LeaveBalanceHistories",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalanceHistories_LeaveRequestId",
                table: "LeaveBalanceHistories",
                column: "LeaveRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_LeaveBalances_EmployeeId_Year",
                table: "LeaveBalances",
                columns: new[] { "EmployeeId", "Year" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeavePolicyConfigs_StaffGroup",
                table: "LeavePolicyConfigs",
                column: "StaffGroup",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTypeConfigs_Code",
                table: "LeaveTypeConfigs",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MakeupScheduleHistories_ChangedByUserId",
                table: "MakeupScheduleHistories",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeupScheduleHistories_MakeupScheduleId",
                table: "MakeupScheduleHistories",
                column: "MakeupScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeupSchedules_ApprovedByUserId",
                table: "MakeupSchedules",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeupSchedules_CreatedByUserId",
                table: "MakeupSchedules",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeupSchedules_LecturerId_MakeupDate",
                table: "MakeupSchedules",
                columns: new[] { "LecturerId", "MakeupDate" });

            migrationBuilder.CreateIndex(
                name: "IX_MakeupSchedules_OriginalScheduleId",
                table: "MakeupSchedules",
                column: "OriginalScheduleId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeupSchedules_RoomName_MakeupDate",
                table: "MakeupSchedules",
                columns: new[] { "RoomName", "MakeupDate" });

            migrationBuilder.CreateIndex(
                name: "IX_RadiusNetworkSessions_EmployeeId",
                table: "RadiusNetworkSessions",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiusNetworkSessions_NetworkConfigId",
                table: "RadiusNetworkSessions",
                column: "NetworkConfigId");

            migrationBuilder.CreateIndex(
                name: "IX_RadiusNetworkSessions_SessionTokenHash",
                table: "RadiusNetworkSessions",
                column: "SessionTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RadiusNetworkSessions_UserId",
                table: "RadiusNetworkSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SchoolCalendarEvents_Year_StartDate_EndDate",
                table: "SchoolCalendarEvents",
                columns: new[] { "Year", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TeachingSchedules_ApprovedByUserId",
                table: "TeachingSchedules",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingSchedules_AssignedByUserId",
                table: "TeachingSchedules",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TeachingSchedules_LecturerId_TeachingDate",
                table: "TeachingSchedules",
                columns: new[] { "LecturerId", "TeachingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TeachingSchedules_RoomName_TeachingDate",
                table: "TeachingSchedules",
                columns: new[] { "RoomName", "TeachingDate" });

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_MakeupSchedules_MakeupScheduleId",
                table: "AttendanceRecords",
                column: "MakeupScheduleId",
                principalTable: "MakeupSchedules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_SchoolNetworkConfigs_NetworkConfigId",
                table: "AttendanceRecords",
                column: "NetworkConfigId",
                principalTable: "SchoolNetworkConfigs",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceRecords_TeachingSchedules_TeachingScheduleId",
                table: "AttendanceRecords",
                column: "TeachingScheduleId",
                principalTable: "TeachingSchedules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequests_LeaveTypeConfigs_LeaveTypeId",
                table: "LeaveRequests",
                column: "LeaveTypeId",
                principalTable: "LeaveTypeConfigs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeaveRequests_StoredFiles_EvidenceFileId",
                table: "LeaveRequests",
                column: "EvidenceFileId",
                principalTable: "StoredFiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Backfill an toàn cho dữ liệu hiện có (không xóa/sửa mất dữ liệu cũ)
            migrationBuilder.Sql(@"
                UPDATE e
                SET e.StaffGroup = N'Lecturer'
                FROM Employees e
                INNER JOIN Positions p ON e.PositionId = p.Id
                WHERE p.Name LIKE N'%Giảng viên%' OR p.Name LIKE N'%Trợ giảng%';

                UPDATE LeaveRequests
                SET LeaveTypeId = 1
                WHERE LeaveTypeId IS NULL;

                UPDATE LeaveRequests
                SET CalculatedDays = CASE
                    WHEN DATEDIFF(DAY, StartDate, EndDate) + 1 <= 0 THEN 1
                    ELSE DATEDIFF(DAY, StartDate, EndDate) + 1
                END
                WHERE CalculatedDays = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_MakeupSchedules_MakeupScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_SchoolNetworkConfigs_NetworkConfigId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceRecords_TeachingSchedules_TeachingScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequests_LeaveTypeConfigs_LeaveTypeId",
                table: "LeaveRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_LeaveRequests_StoredFiles_EvidenceFileId",
                table: "LeaveRequests");

            migrationBuilder.DropTable(
                name: "AttendanceAuditLogs");

            migrationBuilder.DropTable(
                name: "ClassPeriodConfigs");

            migrationBuilder.DropTable(
                name: "LeaveBalanceHistories");

            migrationBuilder.DropTable(
                name: "LeaveBalances");

            migrationBuilder.DropTable(
                name: "LeavePolicyConfigs");

            migrationBuilder.DropTable(
                name: "LeaveTypeConfigs");

            migrationBuilder.DropTable(
                name: "MakeupScheduleHistories");

            migrationBuilder.DropTable(
                name: "RadiusNetworkSessions");

            migrationBuilder.DropTable(
                name: "SchoolCalendarEvents");

            migrationBuilder.DropTable(
                name: "MakeupSchedules");

            migrationBuilder.DropTable(
                name: "SchoolNetworkConfigs");

            migrationBuilder.DropTable(
                name: "TeachingSchedules");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_EvidenceFileId",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_LeaveTypeId",
                table: "LeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_Employee_MakeupSchedule",
                table: "AttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_Employee_TeachingSchedule",
                table: "AttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_Employee_WorkDate_Daily",
                table: "AttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_MakeupScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_NetworkConfigId",
                table: "AttendanceRecords");

            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_TeachingScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "CalculatedDays",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "EvidenceFileId",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "LeaveTypeId",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ReviewedAtUtc",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                table: "LeaveRequests");

            migrationBuilder.DropColumn(
                name: "StaffGroup",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "AttendanceType",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "IsException",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "MakeupScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "NetworkConfigId",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "TeachingScheduleId",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "UpdatedByUserId",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "VerificationDetail",
                table: "AttendanceRecords");

            migrationBuilder.DropColumn(
                name: "VerificationSource",
                table: "AttendanceRecords");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_EmployeeId_WorkDate",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "WorkDate" },
                unique: true);
        }
    }
}

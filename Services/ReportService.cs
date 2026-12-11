using System.IO.Compression;
using System.Security;
using System.Text;
using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Reports;
using QLNhanSu.Exceptions;

namespace QLNhanSu.Services
{
    public interface IReportService
    {
        Task<ComprehensiveReportDto> GetComprehensiveReportAsync(ReportQueryDto query);
        Task<(byte[] Content, string FileName)> ExportExcelAsync(ReportQueryDto query);
    }

    public class ReportService : IReportService
    {
        private readonly AppDbContext _db;
        private readonly ILeaveQuotaService _quota;
        private readonly CurrentUserService _current;

        public ReportService(AppDbContext db, ILeaveQuotaService quota, CurrentUserService current)
        {
            _db = db;
            _quota = quota;
            _current = current;
        }

        public async Task<ComprehensiveReportDto> GetComprehensiveReportAsync(ReportQueryDto query)
        {
            var actor = await _current.GetAsync();
            int? forcedEmployeeId = actor.Role == "User" ? await _current.EmployeeIdAsync(actor.Id) : query.EmployeeId;

            var today = VietnamTimeHelper.Today;
            int year = query.Year ?? today.Year;
            DateTime fromDate;
            DateTime toDate;

            if (query.FromDate.HasValue && query.ToDate.HasValue)
            {
                fromDate = query.FromDate.Value.Date;
                toDate = query.ToDate.Value.Date;
                year = fromDate.Year;
            }
            else if (query.Month.HasValue && query.Month.Value is >= 1 and <= 12)
            {
                fromDate = new DateTime(year, query.Month.Value, 1);
                toDate = fromDate.AddMonths(1).AddDays(-1);
            }
            else
            {
                fromDate = new DateTime(year, 1, 1);
                toDate = new DateTime(year, 12, 31);
            }

            if (toDate < fromDate)
                throw new BadRequestException("Ngày kết thúc báo cáo phải sau hoặc bằng ngày bắt đầu.");

            var empQuery = _db.Employees.AsNoTracking()
                .Include(e => e.Department)
                .Include(e => e.Position)
                .Where(e => e.IsActive);

            if (forcedEmployeeId.HasValue)
                empQuery = empQuery.Where(e => e.Id == forcedEmployeeId.Value);
            if (query.DepartmentId.HasValue)
                empQuery = empQuery.Where(e => e.DepartmentId == query.DepartmentId.Value);
            if (!string.IsNullOrWhiteSpace(query.StaffGroup))
                empQuery = empQuery.Where(e => e.StaffGroup == query.StaffGroup.Trim());

            var employees = await empQuery.OrderBy(e => e.FullName).ToListAsync();
            var empIds = employees.Select(e => e.Id).ToList();

            var attendances = await _db.AttendanceRecords.AsNoTracking()
                .Where(a => empIds.Contains(a.EmployeeId) && a.WorkDate >= fromDate && a.WorkDate <= toDate)
                .ToListAsync();

            var teachingSchedules = await _db.TeachingSchedules.AsNoTracking()
                .Include(t => t.MakeupSchedules)
                .Where(t => empIds.Contains(t.LecturerId) && t.TeachingDate >= fromDate && t.TeachingDate <= toDate)
                .ToListAsync();

            var makeupSchedules = await _db.MakeupSchedules.AsNoTracking()
                .Where(m => empIds.Contains(m.LecturerId) && m.MakeupDate >= fromDate && m.MakeupDate <= toDate)
                .ToListAsync();

            var leaves = await _db.LeaveRequests.AsNoTracking()
                .Include(l => l.LeaveType)
                .Where(l => empIds.Contains(l.EmployeeId) && l.StartDate <= toDate && l.EndDate >= fromDate)
                .ToListAsync();

            // Đảm bảo có số dư phép năm cho các nhân viên trong báo cáo
            foreach (var eid in empIds)
                await _quota.EnsureBalanceAsync(eid, year, actor.Id);

            var balances = await _db.LeaveBalances.AsNoTracking()
                .Where(b => empIds.Contains(b.EmployeeId) && b.Year == year)
                .ToDictionaryAsync(b => b.EmployeeId);

            var allYearLeaves = await _db.LeaveRequests.AsNoTracking()
                .Include(l => l.LeaveType)
                .Where(l => empIds.Contains(l.EmployeeId) && l.StartDate.Year == year)
                .ToListAsync();

            var attRows = employees.Select(e =>
            {
                var recs = attendances.Where(a => a.EmployeeId == e.Id).ToList();
                return new AttendanceEmployeeReportRow
                {
                    EmployeeId = e.Id,
                    FullName = e.FullName,
                    DepartmentName = e.Department?.Name ?? "",
                    PositionName = e.Position?.Name ?? "",
                    StaffGroup = e.StaffGroup,
                    TotalSessionsOrDays = recs.Count,
                    CompletedCount = recs.Count(r => r.CheckOutUtc.HasValue),
                    MissingCheckoutCount = recs.Count(r => !r.CheckOutUtc.HasValue),
                    LateCount = recs.Count(r => r.LateMinutes > 0),
                    TotalLateMinutes = recs.Sum(r => r.LateMinutes),
                    EarlyLeaveCount = recs.Count(r => r.EarlyLeaveMinutes > 0),
                    TotalEarlyLeaveMinutes = recs.Sum(r => r.EarlyLeaveMinutes),
                    TotalWorkedMinutes = recs.Sum(r => r.WorkedMinutes),
                    ExceptionCount = recs.Count(r => r.IsException)
                };
            }).ToList();

            var lecturers = employees.Where(e => e.StaffGroup == "Lecturer").ToList();
            var lecturerRows = lecturers.Select(l =>
            {
                var origApproved = teachingSchedules.Where(t => t.LecturerId == l.Id && t.Status == "Approved").ToList();
                var replacedCount = origApproved.Count(t => t.MakeupSchedules.Any(m => m.Status == "Approved"));
                var mkApproved = makeupSchedules.Where(m => m.LecturerId == l.Id && m.Status == "Approved").ToList();
                var effectiveCount = (origApproved.Count - replacedCount) + mkApproved.Count;

                var attCount = attendances.Count(a => a.EmployeeId == l.Id && (a.TeachingScheduleId.HasValue || a.MakeupScheduleId.HasValue));
                var approvedLeaveDays = leaves
                    .Where(lv => lv.EmployeeId == l.Id && lv.Status == "Approved")
                    .Sum(lv => (int)Math.Round(lv.CalculatedDays));

                return new LecturerTeachingReportRow
                {
                    LecturerId = l.Id,
                    LecturerName = l.FullName,
                    DepartmentName = l.Department?.Name ?? "",
                    ApprovedOriginalSessions = origApproved.Count,
                    ReplacedByMakeupSessions = replacedCount,
                    ApprovedMakeupSessions = mkApproved.Count,
                    EffectiveRequiredSessions = effectiveCount,
                    AttendedSessions = attCount,
                    LeaveCoveredSessions = approvedLeaveDays,
                    PendingMakeupCount = makeupSchedules.Count(m => m.LecturerId == l.Id && m.Status == "Pending"),
                    RejectedMakeupCount = makeupSchedules.Count(m => m.LecturerId == l.Id && m.Status == "Rejected")
                };
            }).ToList();

            var leaveRows = employees.Select(e =>
            {
                balances.TryGetValue(e.Id, out var bal);
                var empYearLeaves = allYearLeaves.Where(x => x.EmployeeId == e.Id).ToList();
                var empRangeLeaves = leaves.Where(x => x.EmployeeId == e.Id).ToList();
                var totalEntitled = bal == null ? 0m : bal.BaseEntitledDays + bal.SeniorityDays + bal.CarriedOverDays + bal.AdjustedDays;
                var used = bal?.UsedDays ?? 0m;
                var pendingAnnual = empYearLeaves
                    .Where(x => x.Status == "Pending" && (x.LeaveType == null || x.LeaveType.DeductsAnnualQuota))
                    .Sum(x => x.CalculatedDays);

                return new LeaveEmployeeReportRow
                {
                    EmployeeId = e.Id,
                    FullName = e.FullName,
                    DepartmentName = e.Department?.Name ?? "",
                    StaffGroup = e.StaffGroup,
                    AnnualEntitledDays = totalEntitled,
                    AnnualUsedDays = used,
                    AnnualPendingDays = pendingAnnual,
                    AnnualRemainingDays = totalEntitled - used,
                    StatutoryPaidDays = empRangeLeaves.Where(x => x.Status == "Approved" && x.LeaveType?.Code == "StatutoryPaid").Sum(x => x.CalculatedDays),
                    UnpaidLeaveDays = empRangeLeaves.Where(x => x.Status == "Approved" && x.LeaveType?.Code == "Unpaid").Sum(x => x.CalculatedDays),
                    OtherPolicyDays = empRangeLeaves.Where(x => x.Status == "Approved" && x.LeaveType?.Code == "OtherPolicy").Sum(x => x.CalculatedDays),
                    PendingRequestCount = empRangeLeaves.Count(x => x.Status == "Pending")
                };
            }).ToList();

            var deptRows = employees
                .GroupBy(e => new { e.DepartmentId, DeptName = e.Department?.Name ?? "Chưa phân khoa/phòng" })
                .Select(g =>
                {
                    var dEmpIds = g.Select(x => x.Id).ToHashSet();
                    var dAtt = attendances.Where(a => dEmpIds.Contains(a.EmployeeId)).ToList();
                    var dLeaves = leaveRows.Where(r => dEmpIds.Contains(r.EmployeeId)).ToList();
                    return new DepartmentSummaryReportRow
                    {
                        DepartmentId = g.Key.DepartmentId,
                        DepartmentName = g.Key.DeptName,
                        ActiveEmployees = g.Count(),
                        LecturerCount = g.Count(x => x.StaffGroup == "Lecturer"),
                        SupportStaffCount = g.Count(x => x.StaffGroup == "SupportStaff"),
                        TotalAttendanceRecords = dAtt.Count,
                        TotalLateCount = dAtt.Count(a => a.LateMinutes > 0),
                        TotalAnnualLeaveUsedDays = dLeaves.Sum(r => r.AnnualUsedDays),
                        TotalUnpaidLeaveDays = dLeaves.Sum(r => r.UnpaidLeaveDays),
                        PendingRequestsCount = dLeaves.Sum(r => r.PendingRequestCount) +
                            makeupSchedules.Count(m => dEmpIds.Contains(m.LecturerId) && m.Status == "Pending")
                    };
                })
                .OrderBy(d => d.DepartmentName)
                .ToList();

            int pendingLeavesCount = await _db.LeaveRequests.AsNoTracking()
                .CountAsync(l => empIds.Contains(l.EmployeeId) && l.Status == "Pending");
            int pendingMakeupsCount = await _db.MakeupSchedules.AsNoTracking()
                .CountAsync(m => empIds.Contains(m.LecturerId) && m.Status == "Pending");
            int pendingTeachingsCount = await _db.TeachingSchedules.AsNoTracking()
                .CountAsync(t => empIds.Contains(t.LecturerId) && t.Status == "Pending");

            return new ComprehensiveReportDto
            {
                FromDate = fromDate,
                ToDate = toDate,
                Year = year,
                AttendanceByEmployee = attRows,
                ByDepartment = deptRows,
                LecturerTeaching = lecturerRows,
                LeaveSummary = leaveRows,
                PendingLeaveRequestsCount = pendingLeavesCount,
                PendingMakeupSchedulesCount = pendingMakeupsCount,
                PendingTeachingSchedulesCount = pendingTeachingsCount
            };
        }

        public async Task<(byte[] Content, string FileName)> ExportExcelAsync(ReportQueryDto query)
        {
            var report = await GetComprehensiveReportAsync(query);

            var sheets = new List<(string Name, List<string[]> Rows)>
            {
                ("ChamCongNhanVien", BuildAttendanceSheet(report)),
                ("TongHopPhongBan", BuildDepartmentSheet(report)),
                ("GiangDayVaDayBu", BuildLecturerSheet(report)),
                ("NghiPhepVaHanMuc", BuildLeaveSheet(report))
            };

            var bytes = BuildXlsxWorkbook(sheets);
            var fileName = $"BaoCaoCongPhep_{report.FromDate:yyyyMMdd}_{report.ToDate:yyyyMMdd}.xlsx";
            return (bytes, fileName);
        }

        private static List<string[]> BuildAttendanceSheet(ComprehensiveReportDto r)
        {
            var rows = new List<string[]>
            {
                new[] { "Mã NV", "Họ tên", "Phòng ban", "Chức vụ", "Nhóm", "Số lượt/ngày công", "Hoàn thành", "Thiếu giờ ra", "Số lần trễ", "Phút trễ", "Về sớm", "Phút về sớm", "Tổng phút làm", "Ngoại lệ" }
            };
            foreach (var x in r.AttendanceByEmployee)
            {
                rows.Add(new[]
                {
                    x.EmployeeId.ToString(), x.FullName, x.DepartmentName, x.PositionName,
                    x.StaffGroup == "Lecturer" ? "Giảng viên" : "Nhân viên hỗ trợ",
                    x.TotalSessionsOrDays.ToString(), x.CompletedCount.ToString(), x.MissingCheckoutCount.ToString(),
                    x.LateCount.ToString(), x.TotalLateMinutes.ToString(), x.EarlyLeaveCount.ToString(),
                    x.TotalEarlyLeaveMinutes.ToString(), x.TotalWorkedMinutes.ToString(), x.ExceptionCount.ToString()
                });
            }
            return rows;
        }

        private static List<string[]> BuildDepartmentSheet(ComprehensiveReportDto r)
        {
            var rows = new List<string[]>
            {
                new[] { "Mã PB", "Khoa / Phòng ban", "Tổng NV", "Giảng viên", "Hỗ trợ", "Lượt chấm công", "Lần đi trễ", "Phép năm đã dùng", "Nghỉ không lương", "Đơn chờ duyệt" }
            };
            foreach (var x in r.ByDepartment)
            {
                rows.Add(new[]
                {
                    x.DepartmentId.ToString(), x.DepartmentName, x.ActiveEmployees.ToString(),
                    x.LecturerCount.ToString(), x.SupportStaffCount.ToString(),
                    x.TotalAttendanceRecords.ToString(), x.TotalLateCount.ToString(),
                    x.TotalAnnualLeaveUsedDays.ToString("0.##"), x.TotalUnpaidLeaveDays.ToString("0.##"),
                    x.PendingRequestsCount.ToString()
                });
            }
            return rows;
        }

        private static List<string[]> BuildLecturerSheet(ComprehensiveReportDto r)
        {
            var rows = new List<string[]>
            {
                new[] { "Mã GV", "Giảng viên", "Khoa", "Lịch gốc duyệt", "Đã chuyển dạy bù", "Dạy bù duyệt", "Tổng buổi thực tế", "Đã chấm công", "Nghỉ phép (ngày)", "Dạy bù chờ duyệt", "Dạy bù từ chối" }
            };
            foreach (var x in r.LecturerTeaching)
            {
                rows.Add(new[]
                {
                    x.LecturerId.ToString(), x.LecturerName, x.DepartmentName,
                    x.ApprovedOriginalSessions.ToString(), x.ReplacedByMakeupSessions.ToString(),
                    x.ApprovedMakeupSessions.ToString(), x.EffectiveRequiredSessions.ToString(),
                    x.AttendedSessions.ToString(), x.LeaveCoveredSessions.ToString(),
                    x.PendingMakeupCount.ToString(), x.RejectedMakeupCount.ToString()
                });
            }
            return rows;
        }

        private static List<string[]> BuildLeaveSheet(ComprehensiveReportDto r)
        {
            var rows = new List<string[]>
            {
                new[] { "Mã NV", "Họ tên", "Phòng ban", "Nhóm", "Phép năm được hưởng", "Đã dùng", "Đang chờ duyệt", "Còn lại", "Việc riêng hưởng lương", "Nghỉ không lương", "Chế độ khác", "Số đơn chờ duyệt" }
            };
            foreach (var x in r.LeaveSummary)
            {
                rows.Add(new[]
                {
                    x.EmployeeId.ToString(), x.FullName, x.DepartmentName,
                    x.StaffGroup == "Lecturer" ? "Giảng viên" : "Nhân viên hỗ trợ",
                    x.AnnualEntitledDays.ToString("0.##"), x.AnnualUsedDays.ToString("0.##"),
                    x.AnnualPendingDays.ToString("0.##"), x.AnnualRemainingDays.ToString("0.##"),
                    x.StatutoryPaidDays.ToString("0.##"), x.UnpaidLeaveDays.ToString("0.##"),
                    x.OtherPolicyDays.ToString("0.##"), x.PendingRequestCount.ToString()
                });
            }
            return rows;
        }

        /// <summary>Tạo file .xlsx OpenXML chuẩn đa sheet không phụ thuộc thư viện ngoài.</summary>
        private static byte[] BuildXlsxWorkbook(List<(string Name, List<string[]> Rows)> sheets)
        {
            using var ms = new MemoryStream();
            using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            {
                // [Content_Types].xml
                var ct = new StringBuilder();
                ct.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?>");
                ct.Append(@"<Types xmlns=""http://schemas.openxmlformats.org/package/2006/content-types"">");
                ct.Append(@"<Default Extension=""rels"" ContentType=""application/vnd.openxmlformats-package.relationships+xml""/>");
                ct.Append(@"<Default Extension=""xml"" ContentType=""application/xml""/>");
                ct.Append(@"<Override PartName=""/xl/workbook.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml""/>");
                for (int i = 1; i <= sheets.Count; i++)
                    ct.Append($@"<Override PartName=""/xl/worksheets/sheet{i}.xml"" ContentType=""application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml""/>");
                ct.Append(@"</Types>");
                AddEntry(zip, "[Content_Types].xml", ct.ToString());

                // _rels/.rels
                AddEntry(zip, "_rels/.rels",
                    @"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?><Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships""><Relationship Id=""rId1"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"" Target=""xl/workbook.xml""/></Relationships>");

                // xl/workbook.xml & xl/_rels/workbook.xml.rels
                var wb = new StringBuilder();
                var wbRels = new StringBuilder();
                wb.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?><workbook xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main"" xmlns:r=""http://schemas.openxmlformats.org/officeDocument/2006/relationships""><sheets>");
                wbRels.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?><Relationships xmlns=""http://schemas.openxmlformats.org/package/2006/relationships"">");
                for (int i = 0; i < sheets.Count; i++)
                {
                    int idx = i + 1;
                    wb.Append($@"<sheet name=""{EscapeXml(sheets[i].Name)}"" sheetId=""{idx}"" r:id=""rId{idx}""/>");
                    wbRels.Append($@"<Relationship Id=""rId{idx}"" Type=""http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"" Target=""worksheets/sheet{idx}.xml""/>");
                }
                wb.Append(@"</sheets></workbook>");
                wbRels.Append(@"</Relationships>");
                AddEntry(zip, "xl/workbook.xml", wb.ToString());
                AddEntry(zip, "xl/_rels/workbook.xml.rels", wbRels.ToString());

                // xl/worksheets/sheet{i}.xml
                for (int i = 0; i < sheets.Count; i++)
                {
                    var ws = new StringBuilder();
                    ws.Append(@"<?xml version=""1.0"" encoding=""UTF-8"" standalone=""yes""?><worksheet xmlns=""http://schemas.openxmlformats.org/spreadsheetml/2006/main""><sheetData>");
                    var rows = sheets[i].Rows;
                    for (int r = 0; r < rows.Count; r++)
                    {
                        ws.Append($@"<row r=""{r + 1}"">");
                        var cols = rows[r];
                        for (int c = 0; c < cols.Length; c++)
                        {
                            var cellRef = $"{ColumnLetters(c)}{r + 1}";
                            var val = cols[c] ?? "";
                            if (r > 0 && decimal.TryParse(val, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out _))
                                ws.Append($@"<c r=""{cellRef}""><v>{val}</v></c>");
                            else
                                ws.Append($@"<c r=""{cellRef}"" t=""inlineStr""><is><t>{EscapeXml(val)}</t></is></c>");
                        }
                        ws.Append(@"</row>");
                    }
                    ws.Append(@"</sheetData></worksheet>");
                    AddEntry(zip, $"xl/worksheets/sheet{i + 1}.xml", ws.ToString());
                }
            }

            return ms.ToArray();
        }

        private static void AddEntry(ZipArchive zip, string path, string content)
        {
            var entry = zip.CreateEntry(path, CompressionLevel.Fastest);
            using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            writer.Write(content);
        }

        private static string ColumnLetters(int zeroBased)
        {
            var sb = new StringBuilder();
            int n = zeroBased;
            while (n >= 0)
            {
                sb.Insert(0, (char)('A' + (n % 26)));
                n = (n / 26) - 1;
            }
            return sb.ToString();
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var cleaned = new string(s.Where(ch => ch == 0x9 || ch == 0xA || ch == 0xD || ch >= 0x20).ToArray());
            return SecurityElement.Escape(cleaned) ?? "";
        }
    }
}

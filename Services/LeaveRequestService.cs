using System.Data;
using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public class LeaveRequestService : ILeaveRequestService
    {
        private readonly ILeaveRequestRepository _repo;
        private readonly IEmployeeRepository _empRepo;
        private readonly ITeachingScheduleRepository _teachingRepo;
        private readonly IMakeupScheduleRepository _makeupRepo;
        private readonly ISchoolCalendarRepository _calRepo;
        private readonly ILeaveQuotaService _quota;
        private readonly AppDbContext _db;
        private readonly CurrentUserService _current;

        public LeaveRequestService(
            ILeaveRequestRepository repo,
            IEmployeeRepository empRepo,
            ITeachingScheduleRepository teachingRepo,
            IMakeupScheduleRepository makeupRepo,
            ISchoolCalendarRepository calRepo,
            ILeaveQuotaService quota,
            AppDbContext db,
            CurrentUserService current)
        {
            _repo = repo;
            _empRepo = empRepo;
            _teachingRepo = teachingRepo;
            _makeupRepo = makeupRepo;
            _calRepo = calRepo;
            _quota = quota;
            _db = db;
            _current = current;
        }

        public async Task<PagedResult<LeaveRequestDto>> GetAllAsync(PaginationParameters page)
        {
            return await GetFilteredAsync(new LeaveRequestQueryDto
            {
                PageNumber = page.PageNumber,
                PageSize = page.PageSize
            });
        }

        public async Task<PagedResult<LeaveRequestDto>> GetFilteredAsync(LeaveRequestQueryDto query)
        {
            var actor = await _current.GetAsync();
            int? forcedEmployeeId = actor.Role == "User" ? await _current.EmployeeIdAsync(actor.Id) : null;
            var items = await _repo.GetFilteredAsync(query, forcedEmployeeId);

            var reviewerIds = items.Items
                .Where(x => x.ReviewedByUserId.HasValue)
                .Select(x => x.ReviewedByUserId!.Value)
                .Distinct()
                .ToList();

            var reviewers = reviewerIds.Count > 0
                ? await _db.Users.AsNoTracking()
                    .Where(u => reviewerIds.Contains(u.Id))
                    .ToDictionaryAsync(u => u.Id, u => u.Username)
                : new Dictionary<int, string>();

            return new PagedResult<LeaveRequestDto>(
                items.Items.Select(x => ToDto(x, reviewers)).ToList(),
                items.TotalCount,
                items.PageNumber,
                items.PageSize);
        }

        public async Task<LeaveRequestDto> GetByIdAsync(int id)
        {
            var actor = await _current.GetAsync();
            var leave = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy đơn nghỉ phép Id = {id}.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (leave.EmployeeId != myId)
                    throw new AppException("Bạn không có quyền xem đơn nghỉ phép của người khác.", 403);
            }

            var reviewers = new Dictionary<int, string>();
            if (leave.ReviewedByUserId.HasValue)
            {
                var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == leave.ReviewedByUserId.Value);
                if (u != null) reviewers[u.Id] = u.Username;
            }

            return ToDto(leave, reviewers);
        }

        public async Task<LeavePreviewDto> PreviewDaysAsync(DateTime startDate, DateTime endDate, int? employeeId = null)
        {
            var actor = await _current.GetAsync();
            int targetEmpId;

            if (actor.Role == "User" || !employeeId.HasValue || employeeId.Value <= 0)
                targetEmpId = await _current.EmployeeIdAsync(actor.Id);
            else
                targetEmpId = employeeId.Value;

            if (endDate.Date < startDate.Date)
                throw new BadRequestException("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");

            var employee = await _empRepo.GetByIdAsync(targetEmpId)
                ?? throw new NotFoundException("Không tìm thấy nhân viên.");

            return await CalculateLeaveBreakdownAsync(employee, startDate.Date, endDate.Date);
        }

        public async Task<LeaveRequestDto> CreateAsync(LeaveRequestCreateDto dto)
        {
            var actor = await _current.GetAsync();
            var myEmployeeId = await _current.EmployeeIdAsync(actor.Id);

            // Nếu dto.EmployeeId == 0 thì tự gắn theo tài khoản hiện tại; nếu truyền khác mình thì chặn
            var employeeId = dto.EmployeeId <= 0 ? myEmployeeId : dto.EmployeeId;
            if (employeeId != myEmployeeId)
                throw new AppException("Chỉ được gửi đơn nghỉ phép cho chính mình.", 403);

            var employee = await _empRepo.GetByIdAsync(employeeId)
                ?? throw new BadRequestException("Nhân viên không tồn tại.");
            if (!employee.IsActive)
                throw new BadRequestException("Nhân viên đã ngừng hoạt động.");

            var start = dto.StartDate.Date;
            var end = dto.EndDate.Date;
            if (end < start)
                throw new BadRequestException("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.");

            if ((end - start).TotalDays > 365)
                throw new BadRequestException("Khoảng thời gian một đơn nghỉ không được vượt quá 365 ngày.");

            LeaveTypeConfig leaveType;
            if (dto.LeaveTypeId.HasValue && dto.LeaveTypeId.Value > 0)
            {
                leaveType = await _db.LeaveTypeConfigs.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == dto.LeaveTypeId.Value && t.IsActive)
                    ?? throw new BadRequestException("Loại nghỉ phép không tồn tại hoặc đã ngừng sử dụng.");
            }
            else
            {
                leaveType = await _db.LeaveTypeConfigs.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Code == "AnnualPaid" && t.IsActive)
                    ?? throw new BadRequestException("Chưa cấu hình loại nghỉ phép năm.");
            }

            if (leaveType.RequiresEvidence && !dto.EvidenceFileId.HasValue)
                throw new BadRequestException($"Loại nghỉ '{leaveType.Name}' yêu cầu đính kèm file minh chứng.");

            if (dto.EvidenceFileId.HasValue)
            {
                var file = await _db.StoredFiles.AsNoTracking()
                    .FirstOrDefaultAsync(f => f.Id == dto.EvidenceFileId.Value)
                    ?? throw new BadRequestException("File minh chứng không tồn tại.");
                if (file.OwnerUserId != actor.Id)
                    throw new AppException("Bạn không có quyền sử dụng file minh chứng này.", 403);
            }

            if (await _repo.HasOverlappingRequestAsync(employeeId, start, end))
                throw new AppException("Bạn đã có đơn nghỉ phép đang chờ duyệt hoặc đã duyệt trùng với khoảng thời gian này.", 409);

            var preview = await CalculateLeaveBreakdownAsync(employee, start, end);
            if (preview.CalculatedDays <= 0)
            {
                var emptyMsg = employee.StaffGroup == "Lecturer"
                    ? "Trong khoảng thời gian này bạn không có lịch giảng dạy hoặc dạy bù được duyệt nên không tính là nghỉ phép."
                    : "Khoảng thời gian chọn không có ngày làm việc nào (chỉ gồm Chủ nhật hoặc ngày nghỉ lễ).";
                throw new BadRequestException(emptyMsg);
            }

            if (leaveType.MaxDaysPerRequest.HasValue && preview.CalculatedDays > leaveType.MaxDaysPerRequest.Value)
                throw new BadRequestException($"Loại nghỉ '{leaveType.Name}' tối đa {leaveType.MaxDaysPerRequest.Value} ngày mỗi đơn.");

            // Kiểm tra trước hạn mức phép năm (chưa trừ khi đang Pending!)
            if (leaveType.DeductsAnnualQuota)
            {
                var daysByYear = preview.Breakdown
                    .Where(b => b.Counted)
                    .GroupBy(b => b.Date.Year)
                    .ToDictionary(g => g.Key, g => (decimal)g.Count());

                foreach (var kv in daysByYear)
                {
                    var bal = await _quota.EnsureBalanceAsync(employeeId, kv.Key, actor.Id);
                    if (bal.RemainingDays < kv.Value)
                        throw new BadRequestException($"Số ngày phép năm {kv.Key} còn lại ({bal.RemainingDays} ngày) không đủ cho {kv.Value} ngày xin nghỉ.");
                }
            }

            var leave = new LeaveRequest
            {
                EmployeeId = employeeId,
                LeaveTypeId = leaveType.Id,
                StartDate = start,
                EndDate = end,
                CalculatedDays = preview.CalculatedDays,
                Reason = dto.Reason.Trim(),
                EvidenceFileId = dto.EvidenceFileId,
                CreatedByUserId = actor.Id,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };

            await _repo.AddAsync(leave);
            await _repo.SaveChangesAsync();

            var created = await _repo.GetByIdAsync(leave.Id);
            return ToDto(created!, new Dictionary<int, string>());
        }

        public async Task UpdateStatusAsync(int id, LeaveRequestUpdateStatusDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Không đủ quyền duyệt đơn nghỉ phép.", 403);

            if (dto.Status != "Approved" && dto.Status != "Rejected")
                throw new BadRequestException("Status chỉ được là 'Approved' hoặc 'Rejected'.");

            if (dto.Status == "Rejected" && string.IsNullOrWhiteSpace(dto.RejectionReason))
                throw new BadRequestException("Khi từ chối đơn nghỉ phép bắt buộc phải nhập lý do từ chối.");

            // Khóa giao dịch Serializable + cập nhật điều kiện nguyên tử chống duyệt vượt hạn mức khi gửi đồng thời
            await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var leave = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy đơn nghỉ phép có Id = {id}.");

            if (leave.Status != "Pending")
                throw new AppException("Chỉ được xử lý đơn đang chờ duyệt.", 409);

            // Cấm người dùng tự duyệt đơn của chính mình
            if (leave.CreatedByUserId == actor.Id || leave.Employee?.UserId == actor.Id)
                throw new AppException("Không được phép tự duyệt hoặc tự từ chối đơn nghỉ phép của chính mình.", 403);

            var utcNow = DateTime.UtcNow;

            if (dto.Status == "Rejected")
            {
                var affected = await _db.LeaveRequests
                    .Where(l => l.Id == id && l.Status == "Pending")
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(l => l.Status, "Rejected")
                        .SetProperty(l => l.ReviewedByUserId, actor.Id)
                        .SetProperty(l => l.ReviewedAtUtc, utcNow)
                        .SetProperty(l => l.RejectionReason, dto.RejectionReason!.Trim()));

                if (affected != 1)
                    throw new AppException("Đơn nghỉ phép đã được xử lý đồng thời.", 409);

                await tx.CommitAsync();
                return;
            }

            // Tính lại số ngày nghỉ thực tế tại thời điểm duyệt ở Backend (không tin số lưu sẵn nếu lịch thay đổi)
            var employee = leave.Employee ?? await _empRepo.GetByIdAsync(leave.EmployeeId)
                ?? throw new NotFoundException("Không tìm thấy nhân viên của đơn nghỉ phép.");

            var preview = await CalculateLeaveBreakdownAsync(employee, leave.StartDate.Date, leave.EndDate.Date);
            if (preview.CalculatedDays <= 0)
                throw new BadRequestException("Đơn nghỉ phép không còn ngày làm việc/tiết dạy hợp lệ để duyệt.");

            // Kiểm tra trùng ngày với đơn đã Approved khác
            var hasApprovedOverlap = await _db.LeaveRequests.AnyAsync(x =>
                x.EmployeeId == leave.EmployeeId &&
                x.Id != leave.Id &&
                x.Status == "Approved" &&
                x.StartDate <= leave.EndDate.Date &&
                x.EndDate >= leave.StartDate.Date);
            if (hasApprovedOverlap)
                throw new AppException("Nhân viên đã có đơn nghỉ phép được duyệt trùng thời gian này.", 409);

            bool deductsQuota = leave.LeaveType?.DeductsAnnualQuota ?? true;
            if (deductsQuota)
            {
                var daysByYear = preview.Breakdown
                    .Where(b => b.Counted)
                    .GroupBy(b => b.Date.Year)
                    .ToDictionary(g => g.Key, g => (decimal)g.Count());

                foreach (var kv in daysByYear)
                {
                    var year = kv.Key;
                    var deductDays = kv.Value;

                    // Đảm bảo dòng LeaveBalance tồn tại trước khi khóa/trừ nguyên tử
                    var bal = await _quota.EnsureBalanceAsync(employee.Id, year, actor.Id);
                    var beforeRemaining = bal.RemainingDays;

                    // Cập nhật nguyên tử kiểm tra hạn mức trực tiếp tại SQL Server
                    var updatedQuota = await _db.LeaveBalances
                        .Where(b => b.EmployeeId == employee.Id &&
                                    b.Year == year &&
                                    (b.BaseEntitledDays + b.SeniorityDays + b.CarriedOverDays + b.AdjustedDays - b.UsedDays) >= deductDays)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(b => b.UsedDays, b => b.UsedDays + deductDays)
                            .SetProperty(b => b.UpdatedAtUtc, utcNow));

                    if (updatedQuota != 1)
                        throw new AppException($"Số ngày phép năm {year} còn lại không đủ để duyệt ({deductDays} ngày).", 409);

                    _db.LeaveBalanceHistories.Add(new LeaveBalanceHistory
                    {
                        EmployeeId = employee.Id,
                        Year = year,
                        ChangeType = "ApproveLeave",
                        DaysDelta = -deductDays,
                        BalanceBefore = beforeRemaining,
                        BalanceAfter = beforeRemaining - deductDays,
                        LeaveRequestId = leave.Id,
                        Reason = $"Duyệt đơn nghỉ phép #{leave.Id} ({leave.StartDate:dd/MM/yyyy} - {leave.EndDate:dd/MM/yyyy}).",
                        ChangedByUserId = actor.Id,
                        CreatedAtUtc = utcNow
                    });
                }
            }

            var approvedRows = await _db.LeaveRequests
                .Where(l => l.Id == id && l.Status == "Pending")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(l => l.Status, "Approved")
                    .SetProperty(l => l.CalculatedDays, preview.CalculatedDays)
                    .SetProperty(l => l.ReviewedByUserId, actor.Id)
                    .SetProperty(l => l.ReviewedAtUtc, utcNow)
                    .SetProperty(l => l.RejectionReason, (string?)null));

            if (approvedRows != 1)
                throw new AppException("Đơn nghỉ phép đã được xử lý đồng thời.", 409);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task CancelAsync(int id)
        {
            var actor = await _current.GetAsync();
            var leave = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy đơn nghỉ phép Id = {id}.");

            if (leave.Status != "Pending")
                throw new BadRequestException("Chỉ có thể hủy đơn đang ở trạng thái Chờ duyệt.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (leave.EmployeeId != myId)
                    throw new AppException("Bạn không có quyền hủy đơn của người khác.", 403);
            }

            var affected = await _db.LeaveRequests
                .Where(l => l.Id == id && l.Status == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(l => l.Status, "Cancelled"));

            if (affected != 1)
                throw new AppException("Đơn đã được xử lý trước đó.", 409);
        }

        private async Task<LeavePreviewDto> CalculateLeaveBreakdownAsync(
            Employee employee, DateTime startDate, DateTime endDate)
        {
            var events = await _calRepo.GetActiveEventsInRangeAsync(startDate, endDate);
            var breakdown = new List<LeaveDayBreakdownItem>();

            if (employee.StaffGroup == "Lecturer")
            {
                var regular = await _teachingRepo.GetLecturerSchedulesInRangeAsync(
                    employee.Id, startDate, endDate, approvedOnly: true);
                var makeups = await _makeupRepo.GetApprovedInRangeAsync(
                    employee.Id, startDate, endDate);

                // Chỉ tính các lịch gốc CHƯA bị thay thế bởi lịch dạy bù đã duyệt
                var activeRegularByDate = regular
                    .Where(r => !r.MakeupSchedules.Any(m => m.Status == "Approved"))
                    .GroupBy(r => r.TeachingDate.Date)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var makeupByDate = makeups
                    .GroupBy(m => m.MakeupDate.Date)
                    .ToDictionary(g => g.Key, g => g.ToList());

                for (var d = startDate.Date; d <= endDate.Date; d = d.AddDays(1))
                {
                    var (isHoliday, _, holidayTitle) = SchoolCalendarService.EvaluateDate(events, d, "Lecturer");
                    if (isHoliday)
                    {
                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = false,
                            Note = $"Ngày nghỉ lễ/trường ({holidayTitle}) — không trừ phép"
                        });
                        continue;
                    }

                    activeRegularByDate.TryGetValue(d, out var regList);
                    makeupByDate.TryGetValue(d, out var mkList);
                    int sessionCount = (regList?.Count ?? 0) + (mkList?.Count ?? 0);

                    if (sessionCount > 0)
                    {
                        var labels = new List<string>();
                        if (regList != null)
                            labels.AddRange(regList.Select(r => $"{r.SubjectName} (T{r.StartPeriod}-{r.EndPeriod})"));
                        if (mkList != null)
                            labels.AddRange(mkList.Select(m => $"Dạy bù {m.SubjectName} (T{m.StartPeriod}-{m.EndPeriod})"));

                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = true,
                            Note = $"Có {sessionCount} buổi dạy được duyệt: {string.Join(", ", labels)}"
                        });
                    }
                    else
                    {
                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = false,
                            Note = "Không có tiết dạy thực tế — không trừ phép"
                        });
                    }
                }
            }
            else
            {
                for (var d = startDate.Date; d <= endDate.Date; d = d.AddDays(1))
                {
                    var (isHoliday, isSpecialWorkday, holidayTitle) =
                        SchoolCalendarService.EvaluateDate(events, d, "SupportStaff");

                    if (isHoliday)
                    {
                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = false,
                            Note = $"Ngày nghỉ lễ/trường ({holidayTitle}) — không trừ phép"
                        });
                    }
                    else if (d.DayOfWeek == DayOfWeek.Sunday && !isSpecialWorkday)
                    {
                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = false,
                            Note = "Chủ nhật — ngày nghỉ hằng tuần"
                        });
                    }
                    else
                    {
                        breakdown.Add(new LeaveDayBreakdownItem
                        {
                            Date = d,
                            Counted = true,
                            Note = isSpecialWorkday
                                ? $"Ngày làm việc đặc biệt ({holidayTitle})"
                                : "Ngày làm việc (Thứ 2 - Thứ 7)"
                        });
                    }
                }
            }

            return new LeavePreviewDto
            {
                EmployeeId = employee.Id,
                StaffGroup = employee.StaffGroup,
                StartDate = startDate,
                EndDate = endDate,
                CalculatedDays = breakdown.Count(b => b.Counted),
                Breakdown = breakdown
            };
        }

        private static LeaveRequestDto ToDto(LeaveRequest l, Dictionary<int, string> reviewers)
        {
            string? reviewerName = null;
            if (l.ReviewedByUserId.HasValue)
                reviewers.TryGetValue(l.ReviewedByUserId.Value, out reviewerName);

            return new LeaveRequestDto
            {
                Id = l.Id,
                EmployeeId = l.EmployeeId,
                EmployeeName = l.Employee?.FullName,
                DepartmentName = l.Employee?.Department?.Name,
                StaffGroup = l.Employee?.StaffGroup ?? "",
                LeaveTypeId = l.LeaveTypeId,
                LeaveTypeCode = l.LeaveType?.Code,
                LeaveTypeName = l.LeaveType?.Name ?? "Nghỉ phép năm có lương",
                IsPaid = l.LeaveType?.IsPaid ?? true,
                DeductsAnnualQuota = l.LeaveType?.DeductsAnnualQuota ?? true,
                StartDate = l.StartDate,
                EndDate = l.EndDate,
                CalculatedDays = l.CalculatedDays,
                Reason = l.Reason,
                EvidenceFileId = l.EvidenceFileId,
                EvidenceFileName = l.EvidenceFile?.FileName,
                Status = l.Status,
                CreatedByUserId = l.CreatedByUserId,
                ReviewedByUserId = l.ReviewedByUserId,
                ReviewedByUsername = reviewerName,
                ReviewedAtUtc = l.ReviewedAtUtc,
                RejectionReason = l.RejectionReason,
                CreatedAt = l.CreatedAt
            };
        }
    }
}

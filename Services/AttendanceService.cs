using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Attendance;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public class AttendanceService : IAttendanceService
    {
        private readonly IAttendanceRepository _repo;
        private readonly IWorkShiftRepository _shiftRepo;
        private readonly IEmployeeRepository _empRepo;
        private readonly ITeachingScheduleRepository _teachingRepo;
        private readonly IMakeupScheduleRepository _makeupRepo;
        private readonly ISchoolCalendarRepository _calRepo;
        private readonly INetworkVerificationService _network;
        private readonly AppDbContext _db;
        private readonly CurrentUserService _current;

        public AttendanceService(
            IAttendanceRepository repo,
            IWorkShiftRepository shiftRepo,
            IEmployeeRepository empRepo,
            ITeachingScheduleRepository teachingRepo,
            IMakeupScheduleRepository makeupRepo,
            ISchoolCalendarRepository calRepo,
            INetworkVerificationService network,
            AppDbContext db,
            CurrentUserService current)
        {
            _repo = repo;
            _shiftRepo = shiftRepo;
            _empRepo = empRepo;
            _teachingRepo = teachingRepo;
            _makeupRepo = makeupRepo;
            _calRepo = calRepo;
            _network = network;
            _db = db;
            _current = current;
        }

        private static void ValidateMonth(int year, int month)
        {
            if (year < 2000 || year > 2100 || month < 1 || month > 12)
                throw new BadRequestException("Tháng hoặc năm không hợp lệ.");
        }

        public async Task<TodayAttendanceStatusDto> GetTodayStatusAsync()
        {
            var actor = await _current.GetAsync();
            var employeeId = await _current.EmployeeIdAsync(actor.Id);
            var employee = await _empRepo.GetByIdAsync(employeeId)
                ?? throw new NotFoundException("Không tìm thấy hồ sơ nhân viên.");

            var today = VietnamTimeHelper.Today;
            var networkStatus = await _network.VerifyCurrentRequestAsync(employeeId, actor.Id);
            var calEvents = await _calRepo.GetActiveEventsInRangeAsync(today, today);
            var (isHoliday, isSpecialWorkday, holidayTitle) =
                SchoolCalendarService.EvaluateDate(calEvents, today, employee.StaffGroup);

            var todayRecords = await _repo.GetByEmployeeForDateAsync(employeeId, today);
            var result = new TodayAttendanceStatusDto
            {
                Today = today,
                StaffGroup = employee.StaffGroup,
                IsHolidayToday = isHoliday,
                HolidayTitle = holidayTitle,
                NetworkVerified = networkStatus.IsVerified,
                NetworkVerificationSource = networkStatus.VerificationSource,
                NetworkMessage = networkStatus.Message
            };

            if (employee.StaffGroup == "Lecturer")
            {
                var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
                var sessions = await GetEffectiveLecturerSessionsForDateAsync(employeeId, today, periods);

                foreach (var s in sessions)
                {
                    var rec = s.MakeupScheduleId.HasValue
                        ? todayRecords.FirstOrDefault(r => r.MakeupScheduleId == s.MakeupScheduleId)
                        : todayRecords.FirstOrDefault(r => r.TeachingScheduleId == s.TeachingScheduleId);

                    s.Attendance = rec == null ? null : ToDto(rec, employee.FullName, employee.StaffGroup);
                    result.Sessions.Add(s);
                }

                if (sessions.Count == 0)
                {
                    result.IsAttendanceRequiredToday = false;
                    result.RequirementMessage = isHoliday
                        ? $"Hôm nay là ngày nghỉ ({holidayTitle}). Giảng viên không có lịch dạy và không yêu cầu chấm công."
                        : "Hôm nay bạn không có lịch giảng dạy hoặc lịch dạy bù đã duyệt. Không yêu cầu chấm công.";
                }
                else
                {
                    result.IsAttendanceRequiredToday = true;
                    result.RequirementMessage = $"Hôm nay bạn có {sessions.Count} buổi giảng dạy/dạy bù đã duyệt cần chấm công tại trường.";
                }
            }
            else
            {
                if (isHoliday)
                {
                    result.IsAttendanceRequiredToday = false;
                    result.RequirementMessage = $"Hôm nay là ngày nghỉ ({holidayTitle}). Nhân viên hỗ trợ không yêu cầu chấm công.";
                }
                else if (today.DayOfWeek == DayOfWeek.Sunday && !isSpecialWorkday)
                {
                    result.IsAttendanceRequiredToday = false;
                    result.RequirementMessage = "Hôm nay là Chủ nhật (ngày nghỉ hằng tuần của nhân viên hỗ trợ). Không yêu cầu chấm công.";
                }
                else
                {
                    var assignment = await _shiftRepo.GetAssignmentForDateAsync(employeeId, today);
                    var shift = assignment?.WorkShift;
                    if (shift == null || !shift.IsActive)
                    {
                        result.IsAttendanceRequiredToday = true;
                        result.RequirementMessage = "Bạn chưa được phân ca làm việc có hiệu lực hôm nay. Vui lòng liên hệ Admin/HR.";
                    }
                    else
                    {
                        result.IsAttendanceRequiredToday = true;
                        result.RequirementMessage = isSpecialWorkday
                            ? $"Ngày làm việc đặc biệt ({holidayTitle}) · Ca {shift.Name}."
                            : $"Lịch làm việc Thứ 2 - Thứ 7 · Ca {shift.Name}.";

                        var dailyRec = todayRecords.FirstOrDefault(r => r.TeachingScheduleId == null && r.MakeupScheduleId == null);
                        result.Sessions.Add(new TodaySessionItemDto
                        {
                            SessionType = "WorkShift",
                            Title = shift.Name,
                            Subtitle = shift.BreakStartTime.HasValue && shift.BreakEndTime.HasValue
                                ? $"Nghỉ giữa ca {shift.BreakStartTime:hh\\:mm} - {shift.BreakEndTime:hh\\:mm}"
                                : null,
                            StartTime = shift.StartTime,
                            EndTime = shift.EndTime,
                            GraceMinutes = shift.GraceMinutes,
                            Attendance = dailyRec == null ? null : ToDto(dailyRec, employee.FullName, employee.StaffGroup)
                        });
                    }
                }
            }

            return result;
        }

        public async Task<AttendanceDto> CheckInAsync(CheckInRequestDto? dto = null)
        {
            var actor = await _current.GetAsync();
            var employeeId = await _current.EmployeeIdAsync(actor.Id);
            var employee = await _empRepo.GetByIdAsync(employeeId)
                ?? throw new NotFoundException("Không tìm thấy hồ sơ nhân viên.");

            var networkStatus = await _network.VerifyCurrentRequestAsync(employeeId, actor.Id);
            if (!networkStatus.IsVerified)
                throw new AppException(networkStatus.Message, 403);

            var now = VietnamTimeHelper.Now;
            var date = now.Date;
            var calEvents = await _calRepo.GetActiveEventsInRangeAsync(date, date);
            var (isHoliday, isSpecialWorkday, holidayTitle) =
                SchoolCalendarService.EvaluateDate(calEvents, date, employee.StaffGroup);

            if (employee.StaffGroup == "Lecturer")
                return await CheckInLecturerAsync(actor.Id, employee, now, dto, networkStatus);

            if (isHoliday)
                throw new BadRequestException($"Hôm nay là ngày nghỉ ({holidayTitle}), không yêu cầu chấm công.");

            if (date.DayOfWeek == DayOfWeek.Sunday && !isSpecialWorkday)
                throw new BadRequestException("Chủ nhật là ngày nghỉ hằng tuần của nhân viên hỗ trợ, không yêu cầu chấm công.");

            return await CheckInSupportStaffAsync(actor.Id, employee, now, dto?.Note, networkStatus);
        }

        private async Task<AttendanceDto> CheckInSupportStaffAsync(
            int actorUserId,
            Employee employee,
            DateTime nowLocal,
            string? note,
            DTOs.Calendar.NetworkStatusResponseDto network)
        {
            var date = nowLocal.Date;
            var existing = await _repo.GetByEmployeeAndDateAsync(employee.Id, date);
            if (existing != null)
                throw new AppException("Bạn đã chấm công vào hôm nay.", 409);

            var assignment = await _shiftRepo.GetAssignmentForDateAsync(employee.Id, date);
            var shift = assignment?.WorkShift;
            if (shift == null || !shift.IsActive)
                throw new BadRequestException("Bạn chưa được phân ca làm việc có hiệu lực hôm nay. Vui lòng liên hệ Admin/HR.");

            var scheduledStart = date.Add(shift.StartTime);
            if (nowLocal < scheduledStart.AddMinutes(-30))
                throw new BadRequestException($"Chưa đến giờ chấm công (cho phép trước tối đa 30 phút). Ca của bạn bắt đầu lúc {shift.StartTime:hh\\:mm}.");

            var graceEnd = scheduledStart.AddMinutes(shift.GraceMinutes);
            var late = nowLocal > graceEnd
                ? (int)Math.Ceiling((nowLocal - graceEnd).TotalMinutes)
                : 0;

            var utcNow = DateTime.UtcNow;
            var record = new AttendanceRecord
            {
                EmployeeId = employee.Id,
                WorkDate = date,
                CheckInUtc = utcNow,
                LateMinutes = late,
                EarlyLeaveMinutes = 0,
                WorkedMinutes = 0,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                WorkShiftId = shift.Id,
                ShiftName = shift.Name,
                ShiftStartTime = shift.StartTime,
                ShiftEndTime = shift.EndTime,
                ShiftBreakStartTime = shift.BreakStartTime,
                ShiftBreakEndTime = shift.BreakEndTime,
                ShiftGraceMinutes = shift.GraceMinutes,
                AttendanceType = "Daily",
                NetworkConfigId = network.MatchedNetworkConfigId,
                VerificationSource = network.VerificationSource,
                VerificationDetail = $"{network.MatchedNetworkName} ({network.ClientIp ?? "n/a"})",
                CreatedAt = utcNow
            };

            return await SaveCheckInWithAuditAsync(record, actorUserId, employee, "Bạn đã chấm công vào hôm nay.");
        }

        private async Task<AttendanceDto> CheckInLecturerAsync(
            int actorUserId,
            Employee employee,
            DateTime nowLocal,
            CheckInRequestDto? dto,
            DTOs.Calendar.NetworkStatusResponseDto network)
        {
            var date = nowLocal.Date;
            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
            var sessions = await GetEffectiveLecturerSessionsForDateAsync(employee.Id, date, periods);

            if (sessions.Count == 0)
                throw new BadRequestException("Hôm nay bạn không có lịch giảng dạy hoặc lịch dạy bù được duyệt. Không yêu cầu chấm công.");

            var todayRecords = await _repo.GetByEmployeeForDateAsync(employee.Id, date);
            TodaySessionItemDto? target = null;

            if (dto?.MakeupScheduleId.HasValue == true)
            {
                target = sessions.FirstOrDefault(s => s.MakeupScheduleId == dto.MakeupScheduleId.Value)
                    ?? throw new BadRequestException("Lịch dạy bù được chọn không thuộc lịch giảng dạy được duyệt hôm nay.");
            }
            else if (dto?.TeachingScheduleId.HasValue == true)
            {
                target = sessions.FirstOrDefault(s => s.TeachingScheduleId == dto.TeachingScheduleId.Value)
                    ?? throw new BadRequestException("Lịch giảng dạy được chọn không hợp lệ hoặc đã được chuyển sang dạy bù.");
            }
            else
            {
                var uncheckedSessions = sessions.Where(s =>
                    (s.MakeupScheduleId.HasValue && !todayRecords.Any(r => r.MakeupScheduleId == s.MakeupScheduleId)) ||
                    (s.TeachingScheduleId.HasValue && !todayRecords.Any(r => r.TeachingScheduleId == s.TeachingScheduleId)))
                    .ToList();

                if (uncheckedSessions.Count == 0)
                    throw new AppException("Bạn đã chấm công vào cho tất cả buổi dạy hôm nay.", 409);

                if (uncheckedSessions.Count == 1)
                {
                    target = uncheckedSessions[0];
                }
                else
                {
                    target = uncheckedSessions
                        .FirstOrDefault(s =>
                            nowLocal >= date.Add(s.StartTime).AddMinutes(-30) &&
                            nowLocal <= date.Add(s.EndTime))
                        ?? throw new BadRequestException("Hôm nay bạn có nhiều buổi dạy. Vui lòng chọn đúng buổi dạy cần chấm công.");
                }
            }

            if (target.TeachingScheduleId.HasValue &&
                await _repo.GetByEmployeeAndTeachingScheduleAsync(employee.Id, target.TeachingScheduleId.Value) != null)
            {
                throw new AppException("Bạn đã chấm công vào cho lịch giảng dạy này rồi.", 409);
            }

            if (target.MakeupScheduleId.HasValue &&
                await _repo.GetByEmployeeAndMakeupScheduleAsync(employee.Id, target.MakeupScheduleId.Value) != null)
            {
                throw new AppException("Bạn đã chấm công vào cho lịch dạy bù này rồi.", 409);
            }

            var scheduledStart = date.Add(target.StartTime);
            var scheduledEnd = date.Add(target.EndTime);
            if (nowLocal < scheduledStart.AddMinutes(-30))
                throw new BadRequestException($"Chưa đến giờ chấm công buổi dạy (mở trước tối đa 30 phút, bắt đầu lúc {target.StartTime:hh\\:mm}).");
            if (nowLocal > scheduledEnd.AddMinutes(30))
                throw new BadRequestException($"Đã quá thời gian chấm công cho buổi dạy ({target.StartTime:hh\\:mm} - {target.EndTime:hh\\:mm}). Liên hệ HR để xử lý ngoại lệ.");

            var graceEnd = scheduledStart.AddMinutes(target.GraceMinutes);
            var late = nowLocal > graceEnd
                ? (int)Math.Ceiling((nowLocal - graceEnd).TotalMinutes)
                : 0;

            var utcNow = DateTime.UtcNow;
            var record = new AttendanceRecord
            {
                EmployeeId = employee.Id,
                WorkDate = date,
                CheckInUtc = utcNow,
                LateMinutes = late,
                EarlyLeaveMinutes = 0,
                WorkedMinutes = 0,
                Note = string.IsNullOrWhiteSpace(dto?.Note) ? null : dto.Note.Trim(),
                ShiftName = target.Title,
                ShiftStartTime = target.StartTime,
                ShiftEndTime = target.EndTime,
                ShiftGraceMinutes = target.GraceMinutes,
                AttendanceType = target.MakeupScheduleId.HasValue ? "MakeupTeaching" : "Teaching",
                TeachingScheduleId = target.TeachingScheduleId,
                MakeupScheduleId = target.MakeupScheduleId,
                NetworkConfigId = network.MatchedNetworkConfigId,
                VerificationSource = network.VerificationSource,
                VerificationDetail = $"{network.MatchedNetworkName} ({network.ClientIp ?? "n/a"})",
                CreatedAt = utcNow
            };

            return await SaveCheckInWithAuditAsync(record, actorUserId, employee, "Bạn đã chấm công vào cho buổi dạy này rồi.");
        }

        private async Task<AttendanceDto> SaveCheckInWithAuditAsync(
            AttendanceRecord record, int actorUserId, Employee employee, string duplicateMsg)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            await _repo.AddAsync(record);
            try
            {
                await _repo.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                throw new AppException(duplicateMsg, 409);
            }

            await _repo.AddAuditLogAsync(new AttendanceAuditLog
            {
                AttendanceRecordId = record.Id,
                Action = "CheckIn",
                OldValuesJson = null,
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    record.WorkDate,
                    record.CheckInUtc,
                    record.AttendanceType,
                    record.TeachingScheduleId,
                    record.MakeupScheduleId,
                    record.VerificationSource,
                    record.LateMinutes
                }),
                Reason = record.VerificationDetail,
                ChangedByUserId = actorUserId,
                ChangedAtUtc = DateTime.UtcNow
            });
            await _repo.SaveChangesAsync();
            await tx.CommitAsync();

            return ToDto(record, employee.FullName, employee.StaffGroup);
        }

        public async Task<AttendanceDto> CheckOutAsync(CheckOutRequestDto? dto = null)
        {
            var actor = await _current.GetAsync();
            var employeeId = await _current.EmployeeIdAsync(actor.Id);
            var employee = await _empRepo.GetByIdAsync(employeeId)
                ?? throw new NotFoundException("Không tìm thấy hồ sơ nhân viên.");

            var networkStatus = await _network.VerifyCurrentRequestAsync(employeeId, actor.Id);
            if (!networkStatus.IsVerified)
                throw new AppException(networkStatus.Message, 403);

            var nowLocal = VietnamTimeHelper.Now;
            var todayRecords = await _repo.GetByEmployeeForDateAsync(employeeId, nowLocal.Date);

            AttendanceRecord? record;
            if (dto?.AttendanceRecordId.HasValue == true)
            {
                record = todayRecords.FirstOrDefault(r => r.Id == dto.AttendanceRecordId.Value);
                if (record == null)
                    throw new NotFoundException("Không tìm thấy bản ghi chấm công vào hôm nay.");
            }
            else
            {
                record = todayRecords.LastOrDefault(r => !r.CheckOutUtc.HasValue)
                    ?? todayRecords.LastOrDefault();
            }

            if (record == null)
                throw new BadRequestException("Bạn chưa chấm công vào hôm nay.");
            if (record.CheckOutUtc.HasValue)
                throw new AppException("Bạn đã chấm công ra cho lượt này rồi.", 409);

            var nowUtc = DateTime.UtcNow;
            var checkInLocal = VietnamTimeHelper.ToVietnam(record.CheckInUtc);
            var checkOutLocal = VietnamTimeHelper.ToVietnam(nowUtc);

            var oldJson = JsonSerializer.Serialize(new { record.CheckOutUtc, record.EarlyLeaveMinutes, record.WorkedMinutes });

            record.CheckOutUtc = nowUtc;
            RecalculateMetrics(record, checkInLocal, checkOutLocal);
            record.UpdatedAtUtc = nowUtc;
            record.UpdatedByUserId = actor.Id;

            await _repo.AddAuditLogAsync(new AttendanceAuditLog
            {
                AttendanceRecordId = record.Id,
                Action = "CheckOut",
                OldValuesJson = oldJson,
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    record.CheckOutUtc,
                    record.EarlyLeaveMinutes,
                    record.WorkedMinutes,
                    networkStatus.VerificationSource
                }),
                Reason = $"Chấm công ra qua {networkStatus.VerificationSource}",
                ChangedByUserId = actor.Id,
                ChangedAtUtc = nowUtc
            });

            await _repo.SaveChangesAsync();
            return ToDto(record, employee.FullName, employee.StaffGroup);
        }

        public async Task<AttendanceSummaryDto> GetMyMonthAsync(int year, int month)
        {
            ValidateMonth(year, month);
            var actor = await _current.GetAsync();
            var employeeId = await _current.EmployeeIdAsync(actor.Id);
            var start = new DateTime(year, month, 1);
            var records = await _repo.GetMonthAsync(start, start.AddMonths(1), employeeId);
            return BuildSummary(year, month, records);
        }

        public async Task<AttendanceSummaryDto> GetAllMonthAsync(int year, int month)
        {
            ValidateMonth(year, month);
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền xem bảng công toàn bộ nhân viên.", 403);

            var start = new DateTime(year, month, 1);
            var records = await _repo.GetMonthAsync(start, start.AddMonths(1));
            return BuildSummary(year, month, records);
        }

        public async Task<PagedResult<AttendanceDto>> GetHistoryAsync(AttendanceHistoryQueryDto query)
        {
            var actor = await _current.GetAsync();
            int? forcedEmployeeId = actor.Role == "User" ? await _current.EmployeeIdAsync(actor.Id) : null;
            var paged = await _repo.GetPagedAsync(query, forcedEmployeeId);
            return new PagedResult<AttendanceDto>(
                paged.Items.Select(x => ToDto(x, x.Employee?.FullName, x.Employee?.StaffGroup)).ToList(),
                paged.TotalCount,
                paged.PageNumber,
                paged.PageSize);
        }

        public async Task<AttendanceDto> CreateExceptionAsync(AttendanceExceptionCreateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Chỉ Admin hoặc HR mới được xử lý ngoại lệ chấm công.", 403);

            var employee = await _empRepo.GetByIdAsync(dto.EmployeeId)
                ?? throw new NotFoundException($"Không tìm thấy nhân viên Id = {dto.EmployeeId}.");

            if (dto.CheckOutLocal.HasValue && dto.CheckOutLocal.Value < dto.CheckInLocal)
                throw new BadRequestException("Giờ ra không được trước giờ vào.");

            var workDate = dto.WorkDate.Date;
            var checkInUtc = VietnamTimeHelper.ToUtc(dto.CheckInLocal);
            DateTime? checkOutUtc = dto.CheckOutLocal.HasValue ? VietnamTimeHelper.ToUtc(dto.CheckOutLocal.Value) : null;

            string attType = "Exception";
            string? shiftName = "Ngoại lệ";
            TimeSpan? startTime = null;
            TimeSpan? endTime = null;
            TimeSpan? breakStart = null;
            TimeSpan? breakEnd = null;
            int grace = 5;
            int? shiftId = null;

            if (dto.MakeupScheduleId.HasValue)
            {
                var makeup = await _makeupRepo.GetByIdAsync(dto.MakeupScheduleId.Value)
                    ?? throw new NotFoundException("Không tìm thấy lịch dạy bù.");
                if (makeup.LecturerId != employee.Id || makeup.Status != "Approved")
                    throw new BadRequestException("Lịch dạy bù không hợp lệ hoặc chưa được duyệt.");
                if (await _repo.GetByEmployeeAndMakeupScheduleAsync(employee.Id, makeup.Id) != null)
                    throw new AppException("Lịch dạy bù này đã có bản ghi chấm công.", 409);

                var periods = (await _calRepo.GetPeriodsAsync(true)).ToDictionary(p => p.PeriodNumber);
                periods.TryGetValue(makeup.StartPeriod, out var ps);
                periods.TryGetValue(makeup.EndPeriod, out var pe);
                attType = "MakeupTeaching";
                shiftName = $"Dạy bù: {makeup.SubjectName} (Tiết {makeup.StartPeriod}-{makeup.EndPeriod})";
                startTime = ps?.StartTime;
                endTime = pe?.EndTime;
                grace = ps?.GraceMinutes ?? 10;
            }
            else if (dto.TeachingScheduleId.HasValue)
            {
                var teaching = await _teachingRepo.GetByIdAsync(dto.TeachingScheduleId.Value)
                    ?? throw new NotFoundException("Không tìm thấy lịch giảng dạy.");
                if (teaching.LecturerId != employee.Id || teaching.Status != "Approved")
                    throw new BadRequestException("Lịch giảng dạy không hợp lệ hoặc chưa được duyệt.");
                if (await _repo.GetByEmployeeAndTeachingScheduleAsync(employee.Id, teaching.Id) != null)
                    throw new AppException("Lịch giảng dạy này đã có bản ghi chấm công.", 409);

                var periods = (await _calRepo.GetPeriodsAsync(true)).ToDictionary(p => p.PeriodNumber);
                periods.TryGetValue(teaching.StartPeriod, out var ps);
                periods.TryGetValue(teaching.EndPeriod, out var pe);
                attType = "Teaching";
                shiftName = $"{teaching.SubjectName} (Tiết {teaching.StartPeriod}-{teaching.EndPeriod})";
                startTime = ps?.StartTime;
                endTime = pe?.EndTime;
                grace = ps?.GraceMinutes ?? 10;
            }
            else
            {
                if (await _repo.GetByEmployeeAndDateAsync(employee.Id, workDate) != null)
                    throw new AppException("Nhân viên đã có bản ghi chấm công ngày này. Hãy dùng chức năng Chỉnh sửa.", 409);

                var assignment = await _shiftRepo.GetAssignmentForDateAsync(employee.Id, workDate);
                if (assignment?.WorkShift != null)
                {
                    shiftId = assignment.WorkShift.Id;
                    shiftName = assignment.WorkShift.Name;
                    startTime = assignment.WorkShift.StartTime;
                    endTime = assignment.WorkShift.EndTime;
                    breakStart = assignment.WorkShift.BreakStartTime;
                    breakEnd = assignment.WorkShift.BreakEndTime;
                    grace = assignment.WorkShift.GraceMinutes;
                }
            }

            var utcNow = DateTime.UtcNow;
            var record = new AttendanceRecord
            {
                EmployeeId = employee.Id,
                WorkDate = workDate,
                CheckInUtc = checkInUtc,
                CheckOutUtc = checkOutUtc,
                Note = dto.Reason.Trim(),
                WorkShiftId = shiftId,
                ShiftName = shiftName,
                ShiftStartTime = startTime,
                ShiftEndTime = endTime,
                ShiftBreakStartTime = breakStart,
                ShiftBreakEndTime = breakEnd,
                ShiftGraceMinutes = grace,
                AttendanceType = attType,
                TeachingScheduleId = dto.TeachingScheduleId,
                MakeupScheduleId = dto.MakeupScheduleId,
                VerificationSource = "ManualHR",
                VerificationDetail = $"Xử lý ngoại lệ bởi {actor.Role} #{actor.Id}",
                IsException = true,
                CreatedAt = utcNow,
                UpdatedAtUtc = utcNow,
                UpdatedByUserId = actor.Id
            };

            RecalculateMetrics(record, dto.CheckInLocal, dto.CheckOutLocal);

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _repo.AddAsync(record);
            await _repo.SaveChangesAsync();
            await _repo.AddAuditLogAsync(new AttendanceAuditLog
            {
                AttendanceRecordId = record.Id,
                Action = "ExceptionCreate",
                OldValuesJson = null,
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    record.WorkDate,
                    record.CheckInUtc,
                    record.CheckOutUtc,
                    record.AttendanceType,
                    record.WorkedMinutes
                }),
                Reason = dto.Reason.Trim(),
                ChangedByUserId = actor.Id,
                ChangedAtUtc = utcNow
            });
            await _repo.SaveChangesAsync();
            await tx.CommitAsync();

            return ToDto(record, employee.FullName, employee.StaffGroup);
        }

        public async Task<AttendanceDto> UpdateManualAsync(int id, AttendanceManualUpdateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Chỉ Admin hoặc HR mới được chỉnh sửa chấm công.", 403);

            if (dto.CheckOutLocal.HasValue && dto.CheckOutLocal.Value < dto.CheckInLocal)
                throw new BadRequestException("Giờ ra không được trước giờ vào.");

            var record = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy bản ghi chấm công Id = {id}.");

            var oldSnapshot = JsonSerializer.Serialize(new
            {
                record.CheckInUtc,
                record.CheckOutUtc,
                record.LateMinutes,
                record.EarlyLeaveMinutes,
                record.WorkedMinutes,
                record.Note
            });

            var utcNow = DateTime.UtcNow;
            record.CheckInUtc = VietnamTimeHelper.ToUtc(dto.CheckInLocal);
            record.CheckOutUtc = dto.CheckOutLocal.HasValue ? VietnamTimeHelper.ToUtc(dto.CheckOutLocal.Value) : null;
            record.IsException = true;
            record.UpdatedAtUtc = utcNow;
            record.UpdatedByUserId = actor.Id;
            record.Note = dto.Reason.Trim();

            RecalculateMetrics(record, dto.CheckInLocal, dto.CheckOutLocal);

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _repo.AddAuditLogAsync(new AttendanceAuditLog
            {
                AttendanceRecordId = record.Id,
                Action = "ManualEdit",
                OldValuesJson = oldSnapshot,
                NewValuesJson = JsonSerializer.Serialize(new
                {
                    record.CheckInUtc,
                    record.CheckOutUtc,
                    record.LateMinutes,
                    record.EarlyLeaveMinutes,
                    record.WorkedMinutes,
                    record.Note
                }),
                Reason = dto.Reason.Trim(),
                ChangedByUserId = actor.Id,
                ChangedAtUtc = utcNow
            });
            await _repo.SaveChangesAsync();
            await tx.CommitAsync();

            return ToDto(record, record.Employee?.FullName, record.Employee?.StaffGroup);
        }

        public async Task<List<AttendanceAuditLogDto>> GetAuditLogsAsync(int attendanceRecordId)
        {
            var actor = await _current.GetAsync();
            var record = await _repo.GetByIdAsync(attendanceRecordId)
                ?? throw new NotFoundException($"Không tìm thấy bản ghi chấm công Id = {attendanceRecordId}.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (record.EmployeeId != myId)
                    throw new AppException("Bạn không có quyền xem lịch sử chấm công của người khác.", 403);
            }

            var logs = await _repo.GetAuditLogsAsync(attendanceRecordId);
            return logs.Select(l => new AttendanceAuditLogDto
            {
                Id = l.Id,
                AttendanceRecordId = l.AttendanceRecordId,
                Action = l.Action,
                OldValuesJson = l.OldValuesJson,
                NewValuesJson = l.NewValuesJson,
                Reason = l.Reason,
                ChangedByUserId = l.ChangedByUserId,
                ChangedByUsername = l.ChangedByUser?.Username,
                ChangedAtUtc = l.ChangedAtUtc
            }).ToList();
        }

        private async Task<List<TodaySessionItemDto>> GetEffectiveLecturerSessionsForDateAsync(
            int lecturerId, DateTime date, Dictionary<int, ClassPeriodConfig> periods)
        {
            var result = new List<TodaySessionItemDto>();

            var regular = await _teachingRepo.GetLecturerSchedulesInRangeAsync(lecturerId, date, date, approvedOnly: true);
            foreach (var s in regular)
            {
                // Nếu lịch gốc đã có lịch dạy bù được duyệt thì không yêu cầu chấm công ở ngày gốc nữa
                if (s.MakeupSchedules.Any(m => m.Status == "Approved"))
                    continue;

                periods.TryGetValue(s.StartPeriod, out var ps);
                periods.TryGetValue(s.EndPeriod, out var pe);
                result.Add(new TodaySessionItemDto
                {
                    SessionType = "Teaching",
                    TeachingScheduleId = s.Id,
                    Title = $"{s.SubjectName} · Lớp {s.ClassName}",
                    Subtitle = $"Lịch dạy gốc · Tiết {s.StartPeriod}-{s.EndPeriod} · Phòng {s.RoomName}",
                    StartTime = ps?.StartTime ?? new TimeSpan(7, 0, 0),
                    EndTime = pe?.EndTime ?? new TimeSpan(11, 35, 0),
                    GraceMinutes = ps?.GraceMinutes ?? 10
                });
            }

            var makeups = await _makeupRepo.GetApprovedInRangeAsync(lecturerId, date, date);
            foreach (var m in makeups)
            {
                periods.TryGetValue(m.StartPeriod, out var ps);
                periods.TryGetValue(m.EndPeriod, out var pe);
                result.Add(new TodaySessionItemDto
                {
                    SessionType = "MakeupTeaching",
                    MakeupScheduleId = m.Id,
                    Title = $"[Dạy bù] {m.SubjectName} · Lớp {m.ClassName}",
                    Subtitle = $"Bù ngày {m.OriginalDate:dd/MM/yyyy} · Tiết {m.StartPeriod}-{m.EndPeriod} · Phòng {m.RoomName}",
                    StartTime = ps?.StartTime ?? new TimeSpan(7, 0, 0),
                    EndTime = pe?.EndTime ?? new TimeSpan(11, 35, 0),
                    GraceMinutes = ps?.GraceMinutes ?? 10
                });
            }

            return result.OrderBy(x => x.StartTime).ToList();
        }

        private static void RecalculateMetrics(AttendanceRecord record, DateTime checkInLocal, DateTime? checkOutLocal)
        {
            var date = record.WorkDate.Date;
            if (record.ShiftStartTime.HasValue)
            {
                var graceEnd = date.Add(record.ShiftStartTime.Value).AddMinutes(record.ShiftGraceMinutes ?? 5);
                record.LateMinutes = checkInLocal > graceEnd
                    ? (int)Math.Ceiling((checkInLocal - graceEnd).TotalMinutes)
                    : 0;
            }

            if (!checkOutLocal.HasValue)
            {
                record.EarlyLeaveMinutes = 0;
                record.WorkedMinutes = 0;
                return;
            }

            var shiftEnd = record.ShiftEndTime.HasValue
                ? date.Add(record.ShiftEndTime.Value)
                : date.AddHours(17);

            record.EarlyLeaveMinutes = checkOutLocal.Value < shiftEnd
                ? (int)Math.Ceiling((shiftEnd - checkOutLocal.Value).TotalMinutes)
                : 0;

            var total = Math.Max(0, (int)Math.Floor((checkOutLocal.Value - checkInLocal).TotalMinutes));
            var breakMinutes = 0;
            if (record.ShiftBreakStartTime.HasValue && record.ShiftBreakEndTime.HasValue)
            {
                var breakStart = date.Add(record.ShiftBreakStartTime.Value);
                var breakEnd = date.Add(record.ShiftBreakEndTime.Value);
                var overlapStart = checkInLocal > breakStart ? checkInLocal : breakStart;
                var overlapEnd = checkOutLocal.Value < breakEnd ? checkOutLocal.Value : breakEnd;
                if (overlapEnd > overlapStart)
                    breakMinutes = (int)Math.Floor((overlapEnd - overlapStart).TotalMinutes);
            }

            record.WorkedMinutes = Math.Max(0, total - breakMinutes);
        }

        private static AttendanceSummaryDto BuildSummary(int year, int month, List<AttendanceRecord> records)
        {
            return new AttendanceSummaryDto
            {
                Year = year,
                Month = month,
                TotalWorkDays = records.Count,
                CompletedDays = records.Count(x => x.CheckOutUtc.HasValue),
                MissingCheckoutDays = records.Count(x => !x.CheckOutUtc.HasValue),
                LateDays = records.Count(x => x.LateMinutes > 0),
                EarlyLeaveDays = records.Count(x => x.EarlyLeaveMinutes > 0),
                TotalLateMinutes = records.Sum(x => x.LateMinutes),
                TotalEarlyLeaveMinutes = records.Sum(x => x.EarlyLeaveMinutes),
                TotalWorkedMinutes = records.Sum(x => x.WorkedMinutes),
                Records = records.Select(x => ToDto(x, x.Employee?.FullName, x.Employee?.StaffGroup)).ToList()
            };
        }

        private static AttendanceDto ToDto(AttendanceRecord x, string? employeeName, string? staffGroup)
        {
            string? subject = x.MakeupSchedule?.SubjectName ?? x.TeachingSchedule?.SubjectName;
            string? className = x.MakeupSchedule?.ClassName ?? x.TeachingSchedule?.ClassName;
            string? roomName = x.MakeupSchedule?.RoomName ?? x.TeachingSchedule?.RoomName;
            string? periodRange = x.MakeupSchedule != null
                ? $"Tiết {x.MakeupSchedule.StartPeriod}-{x.MakeupSchedule.EndPeriod}"
                : x.TeachingSchedule != null
                    ? $"Tiết {x.TeachingSchedule.StartPeriod}-{x.TeachingSchedule.EndPeriod}"
                    : null;

            return new AttendanceDto
            {
                Id = x.Id,
                EmployeeId = x.EmployeeId,
                EmployeeName = employeeName ?? "",
                StaffGroup = staffGroup ?? "",
                WorkDate = x.WorkDate,
                CheckInUtc = x.CheckInUtc,
                CheckOutUtc = x.CheckOutUtc,
                LateMinutes = x.LateMinutes,
                EarlyLeaveMinutes = x.EarlyLeaveMinutes,
                WorkedMinutes = x.WorkedMinutes,
                Status = x.CheckOutUtc.HasValue ? "Completed" : "MissingCheckout",
                Note = x.Note,
                ShiftName = x.ShiftName,
                ShiftStartTime = x.ShiftStartTime,
                ShiftEndTime = x.ShiftEndTime,
                AttendanceType = x.AttendanceType,
                TeachingScheduleId = x.TeachingScheduleId,
                MakeupScheduleId = x.MakeupScheduleId,
                SubjectName = subject,
                ClassName = className,
                RoomName = roomName,
                PeriodRange = periodRange,
                VerificationSource = x.VerificationSource,
                VerificationDetail = x.VerificationDetail,
                IsException = x.IsException
            };
        }
    }
}

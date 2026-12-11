using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public interface ITeachingScheduleService
    {
        Task<PagedResult<TeachingScheduleDto>> GetAllAsync(TeachingScheduleQueryDto query);
        Task<TeachingScheduleDto> GetByIdAsync(int id);
        Task<TeachingScheduleDto> CreateAsync(TeachingScheduleCreateDto dto);
        Task UpdateAsync(int id, TeachingScheduleCreateDto dto);
        Task ApproveAsync(int id);
        Task CancelAsync(int id, string? note = null);
        Task DeleteAsync(int id);
    }

    public class TeachingScheduleService : ITeachingScheduleService
    {
        private readonly ITeachingScheduleRepository _repo;
        private readonly IEmployeeRepository _empRepo;
        private readonly ISchoolCalendarRepository _calRepo;
        private readonly CurrentUserService _current;

        public TeachingScheduleService(
            ITeachingScheduleRepository repo,
            IEmployeeRepository empRepo,
            ISchoolCalendarRepository calRepo,
            CurrentUserService current)
        {
            _repo = repo;
            _empRepo = empRepo;
            _calRepo = calRepo;
            _current = current;
        }

        public async Task<PagedResult<TeachingScheduleDto>> GetAllAsync(TeachingScheduleQueryDto query)
        {
            var actor = await _current.GetAsync();
            int? forcedLecturerId = null;

            if (actor.Role == "User")
                forcedLecturerId = await _current.EmployeeIdAsync(actor.Id);

            // Hỗ trợ xem theo day/week/month nếu có ViewMode và FromDate
            if (!string.IsNullOrWhiteSpace(query.ViewMode) && query.FromDate.HasValue && !query.ToDate.HasValue)
            {
                var f = query.FromDate.Value.Date;
                query.ToDate = query.ViewMode.Trim().ToLower() switch
                {
                    "day" => f,
                    "week" => f.AddDays(6),
                    "month" => new DateTime(f.Year, f.Month, 1).AddMonths(1).AddDays(-1),
                    _ => query.ToDate
                };
                if (query.ViewMode.Equals("month", StringComparison.OrdinalIgnoreCase))
                    query.FromDate = new DateTime(f.Year, f.Month, 1);
            }

            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true))
                .ToDictionary(p => p.PeriodNumber);

            var paged = await _repo.GetPagedAsync(query, forcedLecturerId);
            var dtos = paged.Items.Select(x => ToDto(x, periods)).ToList();
            return new PagedResult<TeachingScheduleDto>(dtos, paged.TotalCount, paged.PageNumber, paged.PageSize);
        }

        public async Task<TeachingScheduleDto> GetByIdAsync(int id)
        {
            var actor = await _current.GetAsync();
            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch giảng dạy Id = {id}.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (entity.LecturerId != myId)
                    throw new AppException("Bạn không có quyền xem lịch giảng dạy của giảng viên khác.", 403);
            }

            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true))
                .ToDictionary(p => p.PeriodNumber);
            return ToDto(entity, periods);
        }

        public async Task<TeachingScheduleDto> CreateAsync(TeachingScheduleCreateDto dto)
        {
            var actor = await _current.GetAsync();
            EnsureHr(actor);
            await ValidateAsync(dto, excludeTeachingId: null);

            var isApproved = dto.AutoApprove;
            var entity = new TeachingSchedule
            {
                LecturerId = dto.LecturerId,
                SubjectName = dto.SubjectName.Trim(),
                ClassName = dto.ClassName.Trim(),
                TeachingDate = dto.TeachingDate.Date,
                StartPeriod = dto.StartPeriod,
                EndPeriod = dto.EndPeriod,
                RoomName = dto.RoomName.Trim(),
                AssignedByUserId = actor.Id,
                ApprovedByUserId = isApproved ? actor.Id : null,
                ApprovedAtUtc = isApproved ? DateTime.UtcNow : null,
                Status = isApproved ? "Approved" : "Pending",
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
                CreatedAtUtc = DateTime.UtcNow
            };

            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();

            var created = await _repo.GetByIdAsync(entity.Id);
            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
            return ToDto(created!, periods);
        }

        public async Task UpdateAsync(int id, TeachingScheduleCreateDto dto)
        {
            EnsureHr(await _current.GetAsync());

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch giảng dạy Id = {id}.");

            if (entity.Status == "Cancelled")
                throw new BadRequestException("Không thể chỉnh sửa lịch giảng dạy đã bị hủy.");

            if (entity.MakeupSchedules.Any(m => m.Status == "Approved"))
                throw new BadRequestException("Lịch giảng dạy này đã có lịch dạy bù được duyệt liên kết, không thể sửa đổi lịch gốc.");

            await ValidateAsync(dto, excludeTeachingId: id);

            entity.LecturerId = dto.LecturerId;
            entity.SubjectName = dto.SubjectName.Trim();
            entity.ClassName = dto.ClassName.Trim();
            entity.TeachingDate = dto.TeachingDate.Date;
            entity.StartPeriod = dto.StartPeriod;
            entity.EndPeriod = dto.EndPeriod;
            entity.RoomName = dto.RoomName.Trim();
            entity.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            entity.UpdatedAtUtc = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
        }

        public async Task ApproveAsync(int id)
        {
            var actor = await _current.GetAsync();
            EnsureHr(actor);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch giảng dạy Id = {id}.");

            if (entity.Status == "Cancelled")
                throw new BadRequestException("Không thể duyệt lịch đã bị hủy.");
            if (entity.Status == "Approved")
                return;

            if (await _repo.HasLecturerConflictAsync(entity.LecturerId, entity.TeachingDate, entity.StartPeriod, entity.EndPeriod, excludeTeachingId: id))
                throw new AppException("Giảng viên bị trùng lịch dạy hoặc lịch dạy bù trong khung tiết này.", 409);

            if (await _repo.HasRoomConflictAsync(entity.RoomName, entity.TeachingDate, entity.StartPeriod, entity.EndPeriod, excludeTeachingId: id))
                throw new AppException($"Phòng học {entity.RoomName} đã có lịch sử dụng trong khung tiết này.", 409);

            entity.Status = "Approved";
            entity.ApprovedByUserId = actor.Id;
            entity.ApprovedAtUtc = DateTime.UtcNow;
            entity.UpdatedAtUtc = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
        }

        public async Task CancelAsync(int id, string? note = null)
        {
            EnsureHr(await _current.GetAsync());

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch giảng dạy Id = {id}.");

            if (entity.Status == "Cancelled")
                throw new BadRequestException("Lịch giảng dạy đã ở trạng thái hủy.");

            if (entity.MakeupSchedules.Any(m => m.Status == "Approved" || m.Status == "Pending"))
                throw new BadRequestException("Vui lòng xử lý/hủy lịch dạy bù liên kết trước khi hủy lịch gốc.");

            entity.Status = "Cancelled";
            if (!string.IsNullOrWhiteSpace(note))
                entity.Note = string.IsNullOrWhiteSpace(entity.Note) ? $"Hủy: {note.Trim()}" : $"{entity.Note} | Hủy: {note.Trim()}";
            entity.UpdatedAtUtc = DateTime.UtcNow;

            await _repo.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được quyền xóa vĩnh viễn lịch giảng dạy.", 403);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch giảng dạy Id = {id}.");

            if (await _repo.HasLinkedRecordsAsync(id))
                throw new BadRequestException("Lịch giảng dạy đã phát sinh chấm công hoặc lịch dạy bù liên kết; hãy dùng chức năng Hủy thay vì Xóa.");

            _repo.Remove(entity);
            await _repo.SaveChangesAsync();
        }

        private async Task ValidateAsync(TeachingScheduleCreateDto dto, int? excludeTeachingId)
        {
            if (dto.StartPeriod > dto.EndPeriod)
                throw new BadRequestException("Tiết kết thúc phải lớn hơn hoặc bằng tiết bắt đầu.");

            if (dto.TeachingDate == default)
                throw new BadRequestException("Ngày giảng dạy không hợp lệ.");

            var lecturer = await _empRepo.GetByIdAsync(dto.LecturerId)
                ?? throw new NotFoundException($"Không tìm thấy giảng viên Id = {dto.LecturerId}.");

            if (!lecturer.IsActive)
                throw new BadRequestException("Không thể xếp lịch cho giảng viên đã ngừng hoạt động.");

            if (lecturer.StaffGroup != "Lecturer")
                throw new BadRequestException("Nhân viên được chọn không thuộc nhóm Giảng viên.");

            var periods = await _calRepo.GetPeriodsAsync(includeInactive: false);
            var activePeriodNumbers = periods.Select(p => p.PeriodNumber).ToHashSet();
            for (int p = dto.StartPeriod; p <= dto.EndPeriod; p++)
            {
                if (!activePeriodNumbers.Contains(p))
                    throw new BadRequestException($"Tiết {p} chưa được cấu hình hoặc đang ngừng hoạt động.");
            }

            var calEvents = await _calRepo.GetActiveEventsInRangeAsync(dto.TeachingDate.Date, dto.TeachingDate.Date);
            var (isHoliday, _, holidayTitle) = SchoolCalendarService.EvaluateDate(calEvents, dto.TeachingDate.Date, "Lecturer");
            if (isHoliday)
                throw new BadRequestException($"Ngày {dto.TeachingDate:dd/MM/yyyy} là ngày nghỉ ({holidayTitle}), không thể xếp lịch giảng dạy.");

            if (await _repo.HasLecturerConflictAsync(dto.LecturerId, dto.TeachingDate.Date, dto.StartPeriod, dto.EndPeriod, excludeTeachingId))
                throw new AppException("Giảng viên đã có lịch giảng dạy hoặc dạy bù trùng tiết trong ngày này.", 409);

            if (await _repo.HasRoomConflictAsync(dto.RoomName, dto.TeachingDate.Date, dto.StartPeriod, dto.EndPeriod, excludeTeachingId))
                throw new AppException($"Phòng học {dto.RoomName.Trim()} đã có lớp khác trong khung tiết này.", 409);
        }

        private static void EnsureHr((int Id, string Role) actor)
        {
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền quản lý lịch giảng dạy.", 403);
        }

        private static TeachingScheduleDto ToDto(TeachingSchedule x, Dictionary<int, ClassPeriodConfig> periods)
        {
            periods.TryGetValue(x.StartPeriod, out var pStart);
            periods.TryGetValue(x.EndPeriod, out var pEnd);
            return new TeachingScheduleDto
            {
                Id = x.Id,
                LecturerId = x.LecturerId,
                LecturerName = x.Lecturer?.FullName ?? "",
                DepartmentName = x.Lecturer?.Department?.Name,
                SubjectName = x.SubjectName,
                ClassName = x.ClassName,
                TeachingDate = x.TeachingDate,
                StartPeriod = x.StartPeriod,
                EndPeriod = x.EndPeriod,
                StartTime = pStart?.StartTime,
                EndTime = pEnd?.EndTime,
                RoomName = x.RoomName,
                AssignedByUserId = x.AssignedByUserId,
                AssignedByUsername = x.AssignedByUser?.Username,
                ApprovedByUserId = x.ApprovedByUserId,
                ApprovedByUsername = x.ApprovedByUser?.Username,
                ApprovedAtUtc = x.ApprovedAtUtc,
                Status = x.Status,
                Note = x.Note,
                HasApprovedMakeup = x.MakeupSchedules.Any(m => m.Status == "Approved"),
                CreatedAtUtc = x.CreatedAtUtc
            };
        }
    }
}

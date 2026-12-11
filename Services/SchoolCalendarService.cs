using QLNhanSu.DTOs.Calendar;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public interface ISchoolCalendarService
    {
        Task<PagedResult<SchoolCalendarEventDto>> GetEventsAsync(SchoolCalendarQueryDto query);
        Task<SchoolCalendarEventDto> GetEventByIdAsync(int id);
        Task<SchoolCalendarEventDto> CreateEventAsync(SchoolCalendarEventCreateDto dto);
        Task UpdateEventAsync(int id, SchoolCalendarEventCreateDto dto);
        Task DeleteEventAsync(int id);
        Task<List<ClassPeriodDto>> GetPeriodsAsync(bool includeInactive = false);
        Task UpdatePeriodAsync(int id, ClassPeriodUpdateDto dto);
    }

    public class SchoolCalendarService : ISchoolCalendarService
    {
        private readonly ISchoolCalendarRepository _repo;
        private readonly CurrentUserService _current;

        public SchoolCalendarService(ISchoolCalendarRepository repo, CurrentUserService current)
        {
            _repo = repo;
            _current = current;
        }

        public async Task<PagedResult<SchoolCalendarEventDto>> GetEventsAsync(SchoolCalendarQueryDto query)
        {
            await _current.GetAsync();
            var paged = await _repo.GetPagedAsync(query);
            return new PagedResult<SchoolCalendarEventDto>(
                paged.Items.Select(ToDto).ToList(),
                paged.TotalCount,
                paged.PageNumber,
                paged.PageSize);
        }

        public async Task<SchoolCalendarEventDto> GetEventByIdAsync(int id)
        {
            await _current.GetAsync();
            var item = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy sự kiện lịch nhà trường Id = {id}.");
            return ToDto(item);
        }

        public async Task<SchoolCalendarEventDto> CreateEventAsync(SchoolCalendarEventCreateDto dto)
        {
            var actor = await _current.GetAsync();
            EnsureHr(actor);
            ValidateEvent(dto);

            var entity = new SchoolCalendarEvent
            {
                Year = dto.Year,
                StartDate = dto.StartDate.Date,
                EndDate = dto.EndDate.Date,
                Title = dto.Title.Trim(),
                EventType = dto.EventType.Trim(),
                IsPaid = dto.EventType == "SpecialWorkday" ? true : dto.IsPaid,
                AppliesToGroup = dto.AppliesToGroup.Trim(),
                Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim(),
                IsActive = dto.IsActive,
                CreatedByUserId = actor.Id,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();
            return ToDto(entity);
        }

        public async Task UpdateEventAsync(int id, SchoolCalendarEventCreateDto dto)
        {
            EnsureHr(await _current.GetAsync());
            ValidateEvent(dto);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy sự kiện lịch nhà trường Id = {id}.");

            entity.Year = dto.Year;
            entity.StartDate = dto.StartDate.Date;
            entity.EndDate = dto.EndDate.Date;
            entity.Title = dto.Title.Trim();
            entity.EventType = dto.EventType.Trim();
            entity.IsPaid = dto.EventType == "SpecialWorkday" ? true : dto.IsPaid;
            entity.AppliesToGroup = dto.AppliesToGroup.Trim();
            entity.Note = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
            entity.IsActive = dto.IsActive;

            await _repo.SaveChangesAsync();
        }

        public async Task DeleteEventAsync(int id)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được quyền xóa sự kiện lịch nhà trường.", 403);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy sự kiện lịch nhà trường Id = {id}.");

            _repo.Remove(entity);
            await _repo.SaveChangesAsync();
        }

        public async Task<List<ClassPeriodDto>> GetPeriodsAsync(bool includeInactive = false)
        {
            await _current.GetAsync();
            var items = await _repo.GetPeriodsAsync(includeInactive);
            return items.Select(p => new ClassPeriodDto
            {
                Id = p.Id,
                PeriodNumber = p.PeriodNumber,
                Label = p.Label,
                StartTime = p.StartTime,
                EndTime = p.EndTime,
                GraceMinutes = p.GraceMinutes,
                IsActive = p.IsActive
            }).ToList();
        }

        public async Task UpdatePeriodAsync(int id, ClassPeriodUpdateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được quyền chỉnh sửa khung giờ tiết học.", 403);

            if (dto.EndTime <= dto.StartTime)
                throw new BadRequestException("Giờ kết thúc tiết học phải sau giờ bắt đầu.");

            var period = await _repo.GetPeriodByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy tiết học Id = {id}.");

            period.Label = dto.Label.Trim();
            period.StartTime = dto.StartTime;
            period.EndTime = dto.EndTime;
            period.GraceMinutes = dto.GraceMinutes;
            period.IsActive = dto.IsActive;

            await _repo.SaveChangesAsync();
        }

        private static void ValidateEvent(SchoolCalendarEventCreateDto dto)
        {
            if (dto.EndDate.Date < dto.StartDate.Date)
                throw new BadRequestException("Ngày kết thúc không được trước ngày bắt đầu.");

            if (dto.StartDate.Year != dto.Year && dto.EndDate.Year != dto.Year)
                throw new BadRequestException("Khoảng ngày sự kiện phải thuộc năm đã chọn.");
        }

        private static void EnsureHr((int Id, string Role) actor)
        {
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền quản lý lịch nhà trường.", 403);
        }

        private static SchoolCalendarEventDto ToDto(SchoolCalendarEvent x) => new()
        {
            Id = x.Id,
            Year = x.Year,
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            Title = x.Title,
            EventType = x.EventType,
            IsPaid = x.IsPaid,
            AppliesToGroup = x.AppliesToGroup,
            Note = x.Note,
            IsActive = x.IsActive,
            CreatedAtUtc = x.CreatedAtUtc
        };

        /// <summary>Kiểm tra xem một ngày cụ thể có phải ngày nghỉ (hoặc ngày làm việc đặc biệt) đối với nhóm nhân sự hay không.</summary>
        public static (bool IsHoliday, bool IsSpecialWorkday, string? Title) EvaluateDate(
            IEnumerable<SchoolCalendarEvent> events, DateTime date, string staffGroup)
        {
            var d = date.Date;
            var matching = events.Where(e =>
                e.IsActive &&
                e.StartDate.Date <= d &&
                e.EndDate.Date >= d &&
                (e.AppliesToGroup == "All" || e.AppliesToGroup == staffGroup)).ToList();

            var special = matching.FirstOrDefault(e => e.EventType == "SpecialWorkday");
            if (special != null)
                return (false, true, special.Title);

            var holiday = matching.FirstOrDefault(e =>
                e.EventType is "PublicHoliday" or "SchoolHoliday" or "CompensatoryLeave");
            if (holiday != null)
                return (true, false, holiday.Title);

            return (false, false, null);
        }
    }
}

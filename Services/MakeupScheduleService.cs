using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;

namespace QLNhanSu.Services
{
    public interface IMakeupScheduleService
    {
        Task<PagedResult<MakeupScheduleDto>> GetAllAsync(MakeupScheduleQueryDto query);
        Task<MakeupScheduleDto> GetByIdAsync(int id);
        Task<List<MakeupScheduleHistoryDto>> GetHistoriesAsync(int id);
        Task<MakeupScheduleDto> CreateAsync(MakeupScheduleCreateDto dto);
        Task UpdateAsync(int id, MakeupScheduleCreateDto dto);
        Task DecideAsync(int id, MakeupScheduleDecisionDto dto);
        Task CancelAsync(int id, string? note = null);
    }

    public class MakeupScheduleService : IMakeupScheduleService
    {
        private readonly IMakeupScheduleRepository _repo;
        private readonly ITeachingScheduleRepository _teachingRepo;
        private readonly ISchoolCalendarRepository _calRepo;
        private readonly AppDbContext _db;
        private readonly CurrentUserService _current;

        public MakeupScheduleService(
            IMakeupScheduleRepository repo,
            ITeachingScheduleRepository teachingRepo,
            ISchoolCalendarRepository calRepo,
            AppDbContext db,
            CurrentUserService current)
        {
            _repo = repo;
            _teachingRepo = teachingRepo;
            _calRepo = calRepo;
            _db = db;
            _current = current;
        }

        public async Task<PagedResult<MakeupScheduleDto>> GetAllAsync(MakeupScheduleQueryDto query)
        {
            var actor = await _current.GetAsync();
            int? forcedLecturerId = actor.Role == "User" ? await _current.EmployeeIdAsync(actor.Id) : null;

            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
            var paged = await _repo.GetPagedAsync(query, forcedLecturerId);

            return new PagedResult<MakeupScheduleDto>(
                paged.Items.Select(x => ToDto(x, periods)).ToList(),
                paged.TotalCount,
                paged.PageNumber,
                paged.PageSize);
        }

        public async Task<MakeupScheduleDto> GetByIdAsync(int id)
        {
            var actor = await _current.GetAsync();
            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy bù Id = {id}.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (entity.LecturerId != myId)
                    throw new AppException("Bạn không có quyền xem lịch dạy bù của giảng viên khác.", 403);
            }

            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
            return ToDto(entity, periods);
        }

        public async Task<List<MakeupScheduleHistoryDto>> GetHistoriesAsync(int id)
        {
            var actor = await _current.GetAsync();
            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy bù Id = {id}.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (entity.LecturerId != myId)
                    throw new AppException("Bạn không có quyền xem lịch sử lịch dạy bù này.", 403);
            }

            var histories = await _repo.GetHistoriesAsync(id);
            return histories.Select(h => new MakeupScheduleHistoryDto
            {
                Id = h.Id,
                MakeupScheduleId = h.MakeupScheduleId,
                Action = h.Action,
                OldStatus = h.OldStatus,
                NewStatus = h.NewStatus,
                Detail = h.Detail,
                ChangedByUserId = h.ChangedByUserId,
                ChangedByUsername = h.ChangedByUser?.Username,
                ChangedAtUtc = h.ChangedAtUtc
            }).ToList();
        }

        public async Task<MakeupScheduleDto> CreateAsync(MakeupScheduleCreateDto dto)
        {
            var actor = await _current.GetAsync();
            var original = await _teachingRepo.GetByIdAsync(dto.OriginalScheduleId)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy gốc Id = {dto.OriginalScheduleId}.");

            if (original.Status != "Approved")
                throw new BadRequestException("Chỉ có thể tạo lịch dạy bù từ lịch giảng dạy gốc đã được duyệt.");

            if (actor.Role == "User")
            {
                var myId = await _current.EmployeeIdAsync(actor.Id);
                if (original.LecturerId != myId)
                    throw new AppException("Bạn chỉ có thể tạo lịch dạy bù cho lịch giảng dạy của chính mình.", 403);
            }

            if (await _repo.HasActiveMakeupForOriginalAsync(original.Id))
                throw new AppException("Lịch dạy gốc này đã có lịch dạy bù đang chờ duyệt hoặc đã được duyệt.", 409);

            await ValidateSlotAsync(original.LecturerId, dto.MakeupDate.Date, dto.StartPeriod, dto.EndPeriod, dto.RoomName, excludeMakeupId: null);

            await using var tx = await _db.Database.BeginTransactionAsync();

            var entity = new MakeupSchedule
            {
                LecturerId = original.LecturerId,
                OriginalScheduleId = original.Id,
                OriginalDate = original.TeachingDate.Date,
                MakeupDate = dto.MakeupDate.Date,
                StartPeriod = dto.StartPeriod,
                EndPeriod = dto.EndPeriod,
                SubjectName = original.SubjectName,
                ClassName = original.ClassName,
                RoomName = dto.RoomName.Trim(),
                Reason = dto.Reason.Trim(),
                CreatedByUserId = actor.Id,
                Status = "Pending",
                CreatedAtUtc = DateTime.UtcNow
            };

            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();

            await _repo.AddHistoryAsync(new MakeupScheduleHistory
            {
                MakeupScheduleId = entity.Id,
                Action = "Created",
                OldStatus = null,
                NewStatus = "Pending",
                Detail = $"Tạo lịch dạy bù cho lịch gốc #{original.Id} ({original.TeachingDate:dd/MM/yyyy} Tiết {original.StartPeriod}-{original.EndPeriod}) sang ngày {entity.MakeupDate:dd/MM/yyyy} Tiết {entity.StartPeriod}-{entity.EndPeriod}, phòng {entity.RoomName}.",
                ChangedByUserId = actor.Id,
                ChangedAtUtc = DateTime.UtcNow
            });
            await _repo.SaveChangesAsync();

            await tx.CommitAsync();

            var created = await _repo.GetByIdAsync(entity.Id);
            var periods = (await _calRepo.GetPeriodsAsync(includeInactive: true)).ToDictionary(p => p.PeriodNumber);
            return ToDto(created!, periods);
        }

        public async Task UpdateAsync(int id, MakeupScheduleCreateDto dto)
        {
            var actor = await _current.GetAsync();
            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy bù Id = {id}.");

            if (entity.Status != "Pending")
                throw new BadRequestException("Chỉ có thể chỉnh sửa lịch dạy bù đang ở trạng thái Chờ duyệt.");

            if (actor.Role == "User" && entity.CreatedByUserId != actor.Id)
                throw new AppException("Bạn không có quyền chỉnh sửa lịch dạy bù này.", 403);

            await ValidateSlotAsync(entity.LecturerId, dto.MakeupDate.Date, dto.StartPeriod, dto.EndPeriod, dto.RoomName, excludeMakeupId: id);

            var oldSummary = $"{entity.MakeupDate:dd/MM/yyyy} Tiết {entity.StartPeriod}-{entity.EndPeriod} Phòng {entity.RoomName}";
            entity.MakeupDate = dto.MakeupDate.Date;
            entity.StartPeriod = dto.StartPeriod;
            entity.EndPeriod = dto.EndPeriod;
            entity.RoomName = dto.RoomName.Trim();
            entity.Reason = dto.Reason.Trim();
            entity.UpdatedAtUtc = DateTime.UtcNow;

            await _repo.AddHistoryAsync(new MakeupScheduleHistory
            {
                MakeupScheduleId = entity.Id,
                Action = "Updated",
                OldStatus = "Pending",
                NewStatus = "Pending",
                Detail = $"Cập nhật từ [{oldSummary}] thành [{entity.MakeupDate:dd/MM/yyyy} Tiết {entity.StartPeriod}-{entity.EndPeriod} Phòng {entity.RoomName}].",
                ChangedByUserId = actor.Id,
                ChangedAtUtc = DateTime.UtcNow
            });

            await _repo.SaveChangesAsync();
        }

        public async Task DecideAsync(int id, MakeupScheduleDecisionDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Chỉ Admin hoặc HR mới có quyền duyệt lịch dạy bù.", 403);

            if (dto.Status == "Rejected" && string.IsNullOrWhiteSpace(dto.RejectionReason))
                throw new BadRequestException("Khi từ chối lịch dạy bù bắt buộc phải nhập lý do từ chối.");

            await using var tx = await _db.Database.BeginTransactionAsync();

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy bù Id = {id}.");

            if (entity.Status != "Pending")
                throw new AppException("Lịch dạy bù đã được xử lý trước đó.", 409);

            // Cấm tự duyệt lịch của chính mình
            if (entity.CreatedByUserId == actor.Id || entity.Lecturer?.UserId == actor.Id)
                throw new AppException("Không được phép tự duyệt lịch dạy bù của chính mình.", 403);

            if (dto.Status == "Approved")
            {
                await ValidateSlotAsync(entity.LecturerId, entity.MakeupDate.Date, entity.StartPeriod, entity.EndPeriod, entity.RoomName, excludeMakeupId: id);
            }

            var utcNow = DateTime.UtcNow;
            var affected = await _db.MakeupSchedules
                .Where(m => m.Id == id && m.Status == "Pending")
                .ExecuteUpdateAsync(s => s
                    .SetProperty(m => m.Status, dto.Status)
                    .SetProperty(m => m.ApprovedByUserId, actor.Id)
                    .SetProperty(m => m.ApprovedAtUtc, utcNow)
                    .SetProperty(m => m.RejectionReason, dto.Status == "Rejected" ? dto.RejectionReason!.Trim() : null)
                    .SetProperty(m => m.UpdatedAtUtc, utcNow));

            if (affected != 1)
                throw new AppException("Lịch dạy bù đã được xử lý đồng thời.", 409);

            await _repo.AddHistoryAsync(new MakeupScheduleHistory
            {
                MakeupScheduleId = entity.Id,
                Action = dto.Status,
                OldStatus = "Pending",
                NewStatus = dto.Status,
                Detail = dto.Status == "Approved"
                    ? "Đã duyệt lịch dạy bù."
                    : $"Từ chối: {dto.RejectionReason!.Trim()}",
                ChangedByUserId = actor.Id,
                ChangedAtUtc = utcNow
            });

            await _repo.SaveChangesAsync();
            await tx.CommitAsync();
        }

        public async Task CancelAsync(int id, string? note = null)
        {
            var actor = await _current.GetAsync();
            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy lịch dạy bù Id = {id}.");

            if (entity.Status != "Pending")
                throw new BadRequestException("Chỉ có thể hủy lịch dạy bù đang ở trạng thái Chờ duyệt.");

            if (actor.Role == "User" && entity.CreatedByUserId != actor.Id)
                throw new AppException("Bạn không có quyền hủy lịch dạy bù này.", 403);

            entity.Status = "Cancelled";
            entity.UpdatedAtUtc = DateTime.UtcNow;

            await _repo.AddHistoryAsync(new MakeupScheduleHistory
            {
                MakeupScheduleId = entity.Id,
                Action = "Cancelled",
                OldStatus = "Pending",
                NewStatus = "Cancelled",
                Detail = string.IsNullOrWhiteSpace(note) ? "Người dùng hủy lịch dạy bù." : note.Trim(),
                ChangedByUserId = actor.Id,
                ChangedAtUtc = DateTime.UtcNow
            });

            await _repo.SaveChangesAsync();
        }

        private async Task ValidateSlotAsync(
            int lecturerId, DateTime makeupDate, int startPeriod, int endPeriod, string roomName, int? excludeMakeupId)
        {
            if (startPeriod > endPeriod)
                throw new BadRequestException("Tiết kết thúc phải lớn hơn hoặc bằng tiết bắt đầu.");

            if (string.IsNullOrWhiteSpace(roomName))
                throw new BadRequestException("Phòng học là bắt buộc.");

            var periods = await _calRepo.GetPeriodsAsync(includeInactive: false);
            var activeSet = periods.Select(p => p.PeriodNumber).ToHashSet();
            for (int p = startPeriod; p <= endPeriod; p++)
            {
                if (!activeSet.Contains(p))
                    throw new BadRequestException($"Tiết {p} chưa được cấu hình hoặc đang ngừng hoạt động.");
            }

            var calEvents = await _calRepo.GetActiveEventsInRangeAsync(makeupDate, makeupDate);
            var (isHoliday, _, holidayTitle) = SchoolCalendarService.EvaluateDate(calEvents, makeupDate, "Lecturer");
            if (isHoliday)
                throw new BadRequestException($"Ngày {makeupDate:dd/MM/yyyy} là ngày nghỉ ({holidayTitle}), không thể xếp lịch dạy bù.");

            if (await _teachingRepo.HasLecturerConflictAsync(lecturerId, makeupDate, startPeriod, endPeriod, excludeTeachingId: null, excludeMakeupId: excludeMakeupId))
                throw new AppException("Giảng viên bị trùng lịch giảng dạy hoặc dạy bù khác trong khung tiết này.", 409);

            if (await _teachingRepo.HasRoomConflictAsync(roomName, makeupDate, startPeriod, endPeriod, excludeTeachingId: null, excludeMakeupId: excludeMakeupId))
                throw new AppException($"Phòng học {roomName.Trim()} bị trùng lịch trong khung tiết này.", 409);
        }

        private static MakeupScheduleDto ToDto(MakeupSchedule x, Dictionary<int, ClassPeriodConfig> periods)
        {
            periods.TryGetValue(x.StartPeriod, out var pStart);
            periods.TryGetValue(x.EndPeriod, out var pEnd);
            return new MakeupScheduleDto
            {
                Id = x.Id,
                LecturerId = x.LecturerId,
                LecturerName = x.Lecturer?.FullName ?? "",
                OriginalScheduleId = x.OriginalScheduleId,
                OriginalDate = x.OriginalDate,
                OriginalStartPeriod = x.OriginalSchedule?.StartPeriod ?? 0,
                OriginalEndPeriod = x.OriginalSchedule?.EndPeriod ?? 0,
                OriginalRoomName = x.OriginalSchedule?.RoomName ?? "",
                MakeupDate = x.MakeupDate,
                StartPeriod = x.StartPeriod,
                EndPeriod = x.EndPeriod,
                StartTime = pStart?.StartTime,
                EndTime = pEnd?.EndTime,
                SubjectName = x.SubjectName,
                ClassName = x.ClassName,
                RoomName = x.RoomName,
                Reason = x.Reason,
                CreatedByUserId = x.CreatedByUserId,
                CreatedByUsername = x.CreatedByUser?.Username,
                ApprovedByUserId = x.ApprovedByUserId,
                ApprovedByUsername = x.ApprovedByUser?.Username,
                ApprovedAtUtc = x.ApprovedAtUtc,
                Status = x.Status,
                RejectionReason = x.RejectionReason,
                CreatedAtUtc = x.CreatedAtUtc
            };
        }
    }
}

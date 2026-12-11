using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface ITeachingScheduleRepository
    {
        Task<PagedResult<TeachingSchedule>> GetPagedAsync(TeachingScheduleQueryDto query, int? forcedLecturerId = null);
        Task<TeachingSchedule?> GetByIdAsync(int id);
        Task<List<TeachingSchedule>> GetLecturerSchedulesInRangeAsync(int lecturerId, DateTime fromDate, DateTime toDate, bool approvedOnly = false);
        Task<bool> HasLecturerConflictAsync(int lecturerId, DateTime date, int startPeriod, int endPeriod, int? excludeTeachingId = null, int? excludeMakeupId = null);
        Task<bool> HasRoomConflictAsync(string roomName, DateTime date, int startPeriod, int endPeriod, int? excludeTeachingId = null, int? excludeMakeupId = null);
        Task<bool> HasLinkedRecordsAsync(int teachingScheduleId);
        Task AddAsync(TeachingSchedule entity);
        void Remove(TeachingSchedule entity);
        Task<bool> SaveChangesAsync();
    }

    public class TeachingScheduleRepository : ITeachingScheduleRepository
    {
        private readonly AppDbContext _db;

        public TeachingScheduleRepository(AppDbContext db) => _db = db;

        public async Task<PagedResult<TeachingSchedule>> GetPagedAsync(TeachingScheduleQueryDto q, int? forcedLecturerId = null)
        {
            var query = _db.TeachingSchedules
                .AsNoTracking()
                .Include(x => x.Lecturer).ThenInclude(e => e!.Department)
                .Include(x => x.AssignedByUser)
                .Include(x => x.ApprovedByUser)
                .Include(x => x.MakeupSchedules)
                .AsQueryable();

            var lecturerId = forcedLecturerId ?? q.LecturerId;
            if (lecturerId.HasValue)
                query = query.Where(x => x.LecturerId == lecturerId.Value);

            if (!string.IsNullOrWhiteSpace(q.ClassName))
            {
                var term = q.ClassName.Trim().ToLower();
                query = query.Where(x => x.ClassName.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(q.SubjectName))
            {
                var term = q.SubjectName.Trim().ToLower();
                query = query.Where(x => x.SubjectName.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(q.RoomName))
            {
                var term = q.RoomName.Trim().ToLower();
                query = query.Where(x => x.RoomName.ToLower().Contains(term));
            }

            if (!string.IsNullOrWhiteSpace(q.Status))
                query = query.Where(x => x.Status == q.Status.Trim());

            if (q.FromDate.HasValue)
                query = query.Where(x => x.TeachingDate >= q.FromDate.Value.Date);

            if (q.ToDate.HasValue)
                query = query.Where(x => x.TeachingDate <= q.ToDate.Value.Date);

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(x => x.TeachingDate)
                .ThenBy(x => x.StartPeriod)
                .ThenBy(x => x.Id)
                .Skip(q.Offset)
                .Take(q.PageSize)
                .ToListAsync();

            return new PagedResult<TeachingSchedule>(items, total, q.PageNumber, q.PageSize);
        }

        public Task<TeachingSchedule?> GetByIdAsync(int id)
        {
            return _db.TeachingSchedules
                .Include(x => x.Lecturer).ThenInclude(e => e!.Department)
                .Include(x => x.AssignedByUser)
                .Include(x => x.ApprovedByUser)
                .Include(x => x.MakeupSchedules)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<List<TeachingSchedule>> GetLecturerSchedulesInRangeAsync(
            int lecturerId, DateTime fromDate, DateTime toDate, bool approvedOnly = false)
        {
            var f = fromDate.Date;
            var t = toDate.Date;
            var query = _db.TeachingSchedules
                .AsNoTracking()
                .Include(x => x.MakeupSchedules)
                .Where(x => x.LecturerId == lecturerId && x.TeachingDate >= f && x.TeachingDate <= t);

            if (approvedOnly)
                query = query.Where(x => x.Status == "Approved");
            else
                query = query.Where(x => x.Status != "Cancelled");

            return await query
                .OrderBy(x => x.TeachingDate)
                .ThenBy(x => x.StartPeriod)
                .ToListAsync();
        }

        public async Task<bool> HasLecturerConflictAsync(
            int lecturerId, DateTime date, int startPeriod, int endPeriod,
            int? excludeTeachingId = null, int? excludeMakeupId = null)
        {
            var d = date.Date;

            var teachingConflict = await _db.TeachingSchedules
                .AsNoTracking()
                .Where(x =>
                    x.LecturerId == lecturerId &&
                    x.TeachingDate == d &&
                    x.Status != "Cancelled" &&
                    (!excludeTeachingId.HasValue || x.Id != excludeTeachingId.Value) &&
                    x.StartPeriod <= endPeriod &&
                    x.EndPeriod >= startPeriod)
                // Nếu lịch gốc đã có lịch dạy bù được duyệt chuyển sang ngày khác thì không còn chiếm giờ ở ngày gốc
                .Where(x => !x.MakeupSchedules.Any(m => m.Status == "Approved"))
                .AnyAsync();

            if (teachingConflict) return true;

            var makeupConflict = await _db.MakeupSchedules
                .AsNoTracking()
                .Where(x =>
                    x.LecturerId == lecturerId &&
                    x.MakeupDate == d &&
                    (x.Status == "Approved" || x.Status == "Pending") &&
                    (!excludeMakeupId.HasValue || x.Id != excludeMakeupId.Value) &&
                    x.StartPeriod <= endPeriod &&
                    x.EndPeriod >= startPeriod)
                .AnyAsync();

            return makeupConflict;
        }

        public async Task<bool> HasRoomConflictAsync(
            string roomName, DateTime date, int startPeriod, int endPeriod,
            int? excludeTeachingId = null, int? excludeMakeupId = null)
        {
            var normalizedRoom = roomName.Trim().ToLower();
            var d = date.Date;

            var teachingConflict = await _db.TeachingSchedules
                .AsNoTracking()
                .Where(x =>
                    x.RoomName.ToLower() == normalizedRoom &&
                    x.TeachingDate == d &&
                    x.Status != "Cancelled" &&
                    (!excludeTeachingId.HasValue || x.Id != excludeTeachingId.Value) &&
                    x.StartPeriod <= endPeriod &&
                    x.EndPeriod >= startPeriod)
                .Where(x => !x.MakeupSchedules.Any(m => m.Status == "Approved"))
                .AnyAsync();

            if (teachingConflict) return true;

            var makeupConflict = await _db.MakeupSchedules
                .AsNoTracking()
                .Where(x =>
                    x.RoomName.ToLower() == normalizedRoom &&
                    x.MakeupDate == d &&
                    (x.Status == "Approved" || x.Status == "Pending") &&
                    (!excludeMakeupId.HasValue || x.Id != excludeMakeupId.Value) &&
                    x.StartPeriod <= endPeriod &&
                    x.EndPeriod >= startPeriod)
                .AnyAsync();

            return makeupConflict;
        }

        public async Task<bool> HasLinkedRecordsAsync(int teachingScheduleId)
        {
            var hasMakeup = await _db.MakeupSchedules.AnyAsync(x => x.OriginalScheduleId == teachingScheduleId);
            if (hasMakeup) return true;
            return await _db.AttendanceRecords.AnyAsync(x => x.TeachingScheduleId == teachingScheduleId);
        }

        public async Task AddAsync(TeachingSchedule entity)
            => await _db.TeachingSchedules.AddAsync(entity);

        public void Remove(TeachingSchedule entity)
            => _db.TeachingSchedules.Remove(entity);

        public async Task<bool> SaveChangesAsync()
            => await _db.SaveChangesAsync() > 0;
    }
}

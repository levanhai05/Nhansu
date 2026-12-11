using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface IMakeupScheduleRepository
    {
        Task<PagedResult<MakeupSchedule>> GetPagedAsync(MakeupScheduleQueryDto query, int? forcedLecturerId = null);
        Task<MakeupSchedule?> GetByIdAsync(int id);
        Task<List<MakeupSchedule>> GetApprovedInRangeAsync(int lecturerId, DateTime fromDate, DateTime toDate);
        Task<List<MakeupScheduleHistory>> GetHistoriesAsync(int makeupScheduleId);
        Task<bool> HasActiveMakeupForOriginalAsync(int originalScheduleId, int? excludeId = null);
        Task AddAsync(MakeupSchedule entity);
        Task AddHistoryAsync(MakeupScheduleHistory history);
        Task<bool> SaveChangesAsync();
    }

    public class MakeupScheduleRepository : IMakeupScheduleRepository
    {
        private readonly AppDbContext _db;

        public MakeupScheduleRepository(AppDbContext db) => _db = db;

        public async Task<PagedResult<MakeupSchedule>> GetPagedAsync(MakeupScheduleQueryDto q, int? forcedLecturerId = null)
        {
            var query = _db.MakeupSchedules
                .AsNoTracking()
                .Include(x => x.Lecturer)
                .Include(x => x.OriginalSchedule)
                .Include(x => x.CreatedByUser)
                .Include(x => x.ApprovedByUser)
                .AsQueryable();

            var lecturerId = forcedLecturerId ?? q.LecturerId;
            if (lecturerId.HasValue)
                query = query.Where(x => x.LecturerId == lecturerId.Value);

            if (!string.IsNullOrWhiteSpace(q.Status))
                query = query.Where(x => x.Status == q.Status.Trim());

            if (!string.IsNullOrWhiteSpace(q.SearchTerm))
            {
                var term = q.SearchTerm.Trim().ToLower();
                query = query.Where(x =>
                    x.SubjectName.ToLower().Contains(term) ||
                    x.ClassName.ToLower().Contains(term) ||
                    x.RoomName.ToLower().Contains(term) ||
                    (x.Lecturer != null && x.Lecturer.FullName.ToLower().Contains(term)));
            }

            if (q.FromDate.HasValue)
                query = query.Where(x => x.MakeupDate >= q.FromDate.Value.Date);

            if (q.ToDate.HasValue)
                query = query.Where(x => x.MakeupDate <= q.ToDate.Value.Date);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAtUtc)
                .ThenByDescending(x => x.Id)
                .Skip(q.Offset)
                .Take(q.PageSize)
                .ToListAsync();

            return new PagedResult<MakeupSchedule>(items, total, q.PageNumber, q.PageSize);
        }

        public Task<MakeupSchedule?> GetByIdAsync(int id)
        {
            return _db.MakeupSchedules
                .Include(x => x.Lecturer)
                .Include(x => x.OriginalSchedule)
                .Include(x => x.CreatedByUser)
                .Include(x => x.ApprovedByUser)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<List<MakeupSchedule>> GetApprovedInRangeAsync(int lecturerId, DateTime fromDate, DateTime toDate)
        {
            var f = fromDate.Date;
            var t = toDate.Date;
            return await _db.MakeupSchedules
                .AsNoTracking()
                .Where(x =>
                    x.LecturerId == lecturerId &&
                    x.Status == "Approved" &&
                    x.MakeupDate >= f &&
                    x.MakeupDate <= t)
                .OrderBy(x => x.MakeupDate)
                .ThenBy(x => x.StartPeriod)
                .ToListAsync();
        }

        public async Task<List<MakeupScheduleHistory>> GetHistoriesAsync(int makeupScheduleId)
        {
            return await _db.MakeupScheduleHistories
                .AsNoTracking()
                .Include(x => x.ChangedByUser)
                .Where(x => x.MakeupScheduleId == makeupScheduleId)
                .OrderByDescending(x => x.ChangedAtUtc)
                .ThenByDescending(x => x.Id)
                .ToListAsync();
        }

        public Task<bool> HasActiveMakeupForOriginalAsync(int originalScheduleId, int? excludeId = null)
        {
            return _db.MakeupSchedules.AnyAsync(x =>
                x.OriginalScheduleId == originalScheduleId &&
                (x.Status == "Pending" || x.Status == "Approved") &&
                (!excludeId.HasValue || x.Id != excludeId.Value));
        }

        public async Task AddAsync(MakeupSchedule entity)
            => await _db.MakeupSchedules.AddAsync(entity);

        public async Task AddHistoryAsync(MakeupScheduleHistory history)
            => await _db.MakeupScheduleHistories.AddAsync(history);

        public async Task<bool> SaveChangesAsync()
            => await _db.SaveChangesAsync() > 0;
    }
}

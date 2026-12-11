using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Calendar;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface ISchoolCalendarRepository
    {
        Task<PagedResult<SchoolCalendarEvent>> GetPagedAsync(SchoolCalendarQueryDto query);
        Task<List<SchoolCalendarEvent>> GetActiveEventsInRangeAsync(DateTime startDate, DateTime endDate);
        Task<SchoolCalendarEvent?> GetByIdAsync(int id);
        Task AddAsync(SchoolCalendarEvent item);
        void Remove(SchoolCalendarEvent item);
        Task<List<ClassPeriodConfig>> GetPeriodsAsync(bool includeInactive = false);
        Task<ClassPeriodConfig?> GetPeriodByIdAsync(int id);
        Task<bool> SaveChangesAsync();
    }

    public class SchoolCalendarRepository : ISchoolCalendarRepository
    {
        private readonly AppDbContext _db;

        public SchoolCalendarRepository(AppDbContext db) => _db = db;

        public async Task<PagedResult<SchoolCalendarEvent>> GetPagedAsync(SchoolCalendarQueryDto q)
        {
            var query = _db.SchoolCalendarEvents.AsNoTracking().AsQueryable();

            if (q.IncludeInactive != true)
                query = query.Where(x => x.IsActive);

            if (q.Year.HasValue)
                query = query.Where(x => x.Year == q.Year.Value);

            if (!string.IsNullOrWhiteSpace(q.EventType))
                query = query.Where(x => x.EventType == q.EventType.Trim());

            if (!string.IsNullOrWhiteSpace(q.AppliesToGroup))
                query = query.Where(x => x.AppliesToGroup == q.AppliesToGroup.Trim());

            var total = await query.CountAsync();
            var items = await query
                .OrderBy(x => x.StartDate)
                .ThenBy(x => x.Id)
                .Skip(q.Offset)
                .Take(q.PageSize)
                .ToListAsync();

            return new PagedResult<SchoolCalendarEvent>(items, total, q.PageNumber, q.PageSize);
        }

        public async Task<List<SchoolCalendarEvent>> GetActiveEventsInRangeAsync(DateTime startDate, DateTime endDate)
        {
            var s = startDate.Date;
            var e = endDate.Date;
            return await _db.SchoolCalendarEvents
                .AsNoTracking()
                .Where(x => x.IsActive && x.StartDate <= e && x.EndDate >= s)
                .OrderBy(x => x.StartDate)
                .ToListAsync();
        }

        public Task<SchoolCalendarEvent?> GetByIdAsync(int id)
            => _db.SchoolCalendarEvents.FirstOrDefaultAsync(x => x.Id == id);

        public async Task AddAsync(SchoolCalendarEvent item)
            => await _db.SchoolCalendarEvents.AddAsync(item);

        public void Remove(SchoolCalendarEvent item)
            => _db.SchoolCalendarEvents.Remove(item);

        public async Task<List<ClassPeriodConfig>> GetPeriodsAsync(bool includeInactive = false)
        {
            var query = _db.ClassPeriodConfigs.AsNoTracking();
            if (!includeInactive)
                query = query.Where(x => x.IsActive);
            return await query.OrderBy(x => x.PeriodNumber).ToListAsync();
        }

        public Task<ClassPeriodConfig?> GetPeriodByIdAsync(int id)
            => _db.ClassPeriodConfigs.FirstOrDefaultAsync(x => x.Id == id);

        public async Task<bool> SaveChangesAsync()
            => await _db.SaveChangesAsync() > 0;
    }
}

using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs.Attendance;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public class AttendanceRepository : IAttendanceRepository
    {
        private readonly AppDbContext _db;

        public AttendanceRepository(AppDbContext db)
        {
            _db = db;
        }

        public Task<AttendanceRecord?> GetByIdAsync(int id)
        {
            return _db.AttendanceRecords
                .Include(x => x.Employee)
                .Include(x => x.TeachingSchedule)
                .Include(x => x.MakeupSchedule)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public Task<AttendanceRecord?> GetByEmployeeAndDateAsync(int employeeId, DateTime workDate)
        {
            var d = workDate.Date;
            return _db.AttendanceRecords
                .Include(x => x.Employee)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.WorkDate == d &&
                    x.TeachingScheduleId == null &&
                    x.MakeupScheduleId == null);
        }

        public Task<AttendanceRecord?> GetByEmployeeAndTeachingScheduleAsync(int employeeId, int teachingScheduleId)
        {
            return _db.AttendanceRecords
                .Include(x => x.Employee)
                .Include(x => x.TeachingSchedule)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.TeachingScheduleId == teachingScheduleId);
        }

        public Task<AttendanceRecord?> GetByEmployeeAndMakeupScheduleAsync(int employeeId, int makeupScheduleId)
        {
            return _db.AttendanceRecords
                .Include(x => x.Employee)
                .Include(x => x.MakeupSchedule)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == employeeId &&
                    x.MakeupScheduleId == makeupScheduleId);
        }

        public async Task<List<AttendanceRecord>> GetByEmployeeForDateAsync(int employeeId, DateTime workDate)
        {
            var d = workDate.Date;
            return await _db.AttendanceRecords
                .Include(x => x.Employee)
                .Include(x => x.TeachingSchedule)
                .Include(x => x.MakeupSchedule)
                .Where(x => x.EmployeeId == employeeId && x.WorkDate == d)
                .OrderBy(x => x.CheckInUtc)
                .ToListAsync();
        }

        public async Task<List<AttendanceRecord>> GetMonthAsync(
            DateTime startDate,
            DateTime endDate,
            int? employeeId = null)
        {
            var query = _db.AttendanceRecords
                .AsNoTracking()
                .Include(x => x.Employee)
                .Include(x => x.TeachingSchedule)
                .Include(x => x.MakeupSchedule)
                .Where(x =>
                    x.WorkDate >= startDate &&
                    x.WorkDate < endDate);

            if (employeeId.HasValue)
            {
                query = query.Where(x => x.EmployeeId == employeeId.Value);
            }

            return await query
                .OrderBy(x => x.WorkDate)
                .ThenBy(x => x.EmployeeId)
                .ThenBy(x => x.CheckInUtc)
                .ToListAsync();
        }

        public async Task<PagedResult<AttendanceRecord>> GetPagedAsync(AttendanceHistoryQueryDto q, int? forcedEmployeeId = null)
        {
            var query = _db.AttendanceRecords
                .AsNoTracking()
                .Include(x => x.Employee)
                .Include(x => x.TeachingSchedule)
                .Include(x => x.MakeupSchedule)
                .AsQueryable();

            var empId = forcedEmployeeId ?? q.EmployeeId;
            if (empId.HasValue)
                query = query.Where(x => x.EmployeeId == empId.Value);

            if (q.DepartmentId.HasValue)
                query = query.Where(x => x.Employee != null && x.Employee.DepartmentId == q.DepartmentId.Value);

            if (!string.IsNullOrWhiteSpace(q.StaffGroup))
                query = query.Where(x => x.Employee != null && x.Employee.StaffGroup == q.StaffGroup.Trim());

            if (!string.IsNullOrWhiteSpace(q.AttendanceType))
                query = query.Where(x => x.AttendanceType == q.AttendanceType.Trim());

            if (q.FromDate.HasValue)
                query = query.Where(x => x.WorkDate >= q.FromDate.Value.Date);

            if (q.ToDate.HasValue)
                query = query.Where(x => x.WorkDate <= q.ToDate.Value.Date);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.WorkDate)
                .ThenByDescending(x => x.CheckInUtc)
                .ThenByDescending(x => x.Id)
                .Skip(q.Offset)
                .Take(q.PageSize)
                .ToListAsync();

            return new PagedResult<AttendanceRecord>(items, total, q.PageNumber, q.PageSize);
        }

        public async Task<List<AttendanceAuditLog>> GetAuditLogsAsync(int attendanceRecordId)
        {
            return await _db.AttendanceAuditLogs
                .AsNoTracking()
                .Include(x => x.ChangedByUser)
                .Where(x => x.AttendanceRecordId == attendanceRecordId)
                .OrderByDescending(x => x.ChangedAtUtc)
                .ThenByDescending(x => x.Id)
                .ToListAsync();
        }

        public async Task AddAsync(AttendanceRecord record)
        {
            await _db.AttendanceRecords.AddAsync(record);
        }

        public async Task AddAuditLogAsync(AttendanceAuditLog log)
        {
            await _db.AttendanceAuditLogs.AddAsync(log);
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _db.SaveChangesAsync() > 0;
        }
    }
}

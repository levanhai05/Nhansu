using Microsoft.EntityFrameworkCore;
using QLNhanSu.Data;
using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public class LeaveRequestRepository : ILeaveRequestRepository
    {
        private readonly AppDbContext _db;

        public LeaveRequestRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<LeaveRequest>> GetAllAsync(PaginationParameters page, int? employeeId = null)
        {
            return await GetFilteredAsync(new LeaveRequestQueryDto
            {
                PageNumber = page.PageNumber,
                PageSize = page.PageSize,
                EmployeeId = employeeId
            }, employeeId);
        }

        public async Task<PagedResult<LeaveRequest>> GetFilteredAsync(LeaveRequestQueryDto q, int? forcedEmployeeId = null)
        {
            var query = _db.LeaveRequests
                .AsNoTracking()
                .Include(x => x.Employee).ThenInclude(e => e!.Department)
                .Include(x => x.LeaveType)
                .Include(x => x.EvidenceFile)
                .AsQueryable();

            var empId = forcedEmployeeId ?? q.EmployeeId;
            if (empId.HasValue)
                query = query.Where(x => x.EmployeeId == empId.Value);

            if (q.DepartmentId.HasValue)
                query = query.Where(x => x.Employee != null && x.Employee.DepartmentId == q.DepartmentId.Value);

            if (q.LeaveTypeId.HasValue)
                query = query.Where(x => x.LeaveTypeId == q.LeaveTypeId.Value);

            if (!string.IsNullOrWhiteSpace(q.Status))
                query = query.Where(x => x.Status == q.Status.Trim());

            if (!string.IsNullOrWhiteSpace(q.StaffGroup))
                query = query.Where(x => x.Employee != null && x.Employee.StaffGroup == q.StaffGroup.Trim());

            if (q.FromDate.HasValue)
                query = query.Where(x => x.EndDate >= q.FromDate.Value.Date);

            if (q.ToDate.HasValue)
                query = query.Where(x => x.StartDate <= q.ToDate.Value.Date);

            var total = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .ThenByDescending(x => x.Id)
                .Skip(q.Offset)
                .Take(q.PageSize)
                .ToListAsync();

            return new PagedResult<LeaveRequest>(items, total, q.PageNumber, q.PageSize);
        }

        public async Task<LeaveRequest?> GetByIdAsync(int id)
        {
            return await _db.LeaveRequests
                .Include(l => l.Employee).ThenInclude(e => e!.Department)
                .Include(l => l.LeaveType)
                .Include(l => l.EvidenceFile)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<bool> EmployeeExistsAsync(int employeeId)
        {
            return await _db.Employees.AnyAsync(e => e.Id == employeeId && e.IsActive);
        }

        public Task<bool> HasOverlappingRequestAsync(int employeeId, DateTime startDate, DateTime endDate, int? excludeId = null)
        {
            var s = startDate.Date;
            var e = endDate.Date;
            return _db.LeaveRequests.AnyAsync(x =>
                x.EmployeeId == employeeId &&
                (x.Status == "Pending" || x.Status == "Approved") &&
                (!excludeId.HasValue || x.Id != excludeId.Value) &&
                x.StartDate <= e &&
                x.EndDate >= s);
        }

        public async Task AddAsync(LeaveRequest leaveRequest)
        {
            await _db.LeaveRequests.AddAsync(leaveRequest);
        }

        public async Task<bool> TryResolvePendingAsync(int id, string status)
        {
            var affected = await _db.LeaveRequests
                .Where(l => l.Id == id && l.Status == "Pending")
                .ExecuteUpdateAsync(setters => setters.SetProperty(l => l.Status, status));
            return affected == 1;
        }

        public async Task<bool> SaveChangesAsync()
        {
            return await _db.SaveChangesAsync() > 0;
        }
    }
}

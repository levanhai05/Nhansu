using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface ILeaveRequestRepository
    {
        Task<PagedResult<LeaveRequest>> GetAllAsync(PaginationParameters page, int? employeeId = null);
        Task<PagedResult<LeaveRequest>> GetFilteredAsync(LeaveRequestQueryDto query, int? forcedEmployeeId = null);
        Task<LeaveRequest?> GetByIdAsync(int id);
        Task<bool> EmployeeExistsAsync(int employeeId);
        Task<bool> HasOverlappingRequestAsync(int employeeId, DateTime startDate, DateTime endDate, int? excludeId = null);
        Task AddAsync(LeaveRequest leaveRequest);
        Task<bool> TryResolvePendingAsync(int id, string status);
        Task<bool> SaveChangesAsync();
    }
}

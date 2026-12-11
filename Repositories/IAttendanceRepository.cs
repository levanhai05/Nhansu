using QLNhanSu.DTOs.Attendance;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Models;

namespace QLNhanSu.Repositories
{
    public interface IAttendanceRepository
    {
        Task<AttendanceRecord?> GetByIdAsync(int id);
        Task<AttendanceRecord?> GetByEmployeeAndDateAsync(int employeeId, DateTime workDate);
        Task<AttendanceRecord?> GetByEmployeeAndTeachingScheduleAsync(int employeeId, int teachingScheduleId);
        Task<AttendanceRecord?> GetByEmployeeAndMakeupScheduleAsync(int employeeId, int makeupScheduleId);
        Task<List<AttendanceRecord>> GetByEmployeeForDateAsync(int employeeId, DateTime workDate);
        Task<List<AttendanceRecord>> GetMonthAsync(DateTime startDate, DateTime endDate, int? employeeId = null);
        Task<PagedResult<AttendanceRecord>> GetPagedAsync(AttendanceHistoryQueryDto query, int? forcedEmployeeId = null);
        Task<List<AttendanceAuditLog>> GetAuditLogsAsync(int attendanceRecordId);
        Task AddAsync(AttendanceRecord record);
        Task AddAuditLogAsync(AttendanceAuditLog log);
        Task<bool> SaveChangesAsync();
    }
}

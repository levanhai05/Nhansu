using QLNhanSu.DTOs.Attendance;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.Services
{
    public interface IAttendanceService
    {
        Task<TodayAttendanceStatusDto> GetTodayStatusAsync();
        Task<AttendanceDto> CheckInAsync(CheckInRequestDto? dto = null);
        Task<AttendanceDto> CheckOutAsync(CheckOutRequestDto? dto = null);
        Task<AttendanceSummaryDto> GetMyMonthAsync(int year, int month);
        Task<AttendanceSummaryDto> GetAllMonthAsync(int year, int month);
        Task<PagedResult<AttendanceDto>> GetHistoryAsync(AttendanceHistoryQueryDto query);
        Task<AttendanceDto> CreateExceptionAsync(AttendanceExceptionCreateDto dto);
        Task<AttendanceDto> UpdateManualAsync(int id, AttendanceManualUpdateDto dto);
        Task<List<AttendanceAuditLogDto>> GetAuditLogsAsync(int attendanceRecordId);
    }
}

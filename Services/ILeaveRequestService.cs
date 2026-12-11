using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;

namespace QLNhanSu.Services
{
    public interface ILeaveRequestService
    {
        Task<PagedResult<LeaveRequestDto>> GetAllAsync(PaginationParameters page);
        Task<PagedResult<LeaveRequestDto>> GetFilteredAsync(LeaveRequestQueryDto query);
        Task<LeaveRequestDto> GetByIdAsync(int id);
        Task<LeavePreviewDto> PreviewDaysAsync(DateTime startDate, DateTime endDate, int? employeeId = null);
        Task<LeaveRequestDto> CreateAsync(LeaveRequestCreateDto dto);
        Task UpdateStatusAsync(int id, LeaveRequestUpdateStatusDto dto);
        Task CancelAsync(int id);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    /// <summary>
    /// Quản lý Đơn xin nghỉ phép, Loại nghỉ, Chính sách phép năm và Số dư phép của nhân viên.
    /// </summary>
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class LeaveRequestsController : ControllerBase
    {
        private readonly ILeaveRequestService _leaveRequestService;
        private readonly ILeaveQuotaService _quotaService;

        public LeaveRequestsController(ILeaveRequestService leaveRequestService, ILeaveQuotaService quotaService)
        {
            _leaveRequestService = leaveRequestService;
            _quotaService = quotaService;
        }

        /// <summary>Admin/HR xem tất cả (có lọc); User chỉ xem đơn của mình.</summary>
        [HttpGet]
        public async Task<ActionResult<PagedResult<LeaveRequestDto>>> GetAll([FromQuery] LeaveRequestQueryDto query)
            => Ok(await _leaveRequestService.GetFilteredAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<LeaveRequestDto>> GetById(int id)
            => Ok(await _leaveRequestService.GetByIdAsync(id));

        /// <summary>Tính trước số ngày nghỉ hợp lệ theo lịch Giảng viên / Nhân viên hỗ trợ và ngày lễ.</summary>
        [HttpGet("preview-days")]
        public async Task<ActionResult<LeavePreviewDto>> PreviewDays(
            [FromQuery] DateTime startDate,
            [FromQuery] DateTime endDate,
            [FromQuery] int? employeeId = null)
            => Ok(await _leaveRequestService.PreviewDaysAsync(startDate, endDate, employeeId));

        [HttpPost]
        public async Task<ActionResult<LeaveRequestDto>> Create(LeaveRequestCreateDto dto)
            => Ok(await _leaveRequestService.CreateAsync(dto));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, LeaveRequestUpdateStatusDto dto)
        {
            await _leaveRequestService.UpdateStatusAsync(id, dto);
            return NoContent();
        }

        [HttpPut("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            await _leaveRequestService.CancelAsync(id);
            return NoContent();
        }

        [HttpGet("types")]
        public async Task<ActionResult<List<LeaveTypeConfigDto>>> GetLeaveTypes([FromQuery] bool includeInactive = false)
            => Ok(await _quotaService.GetLeaveTypesAsync(includeInactive));

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("types/{id:int}")]
        public async Task<IActionResult> UpdateLeaveType(int id, LeaveTypeUpdateDto dto)
        {
            await _quotaService.UpdateLeaveTypeAsync(id, dto);
            return NoContent();
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpGet("policies")]
        public async Task<ActionResult<List<LeavePolicyConfigDto>>> GetPolicies()
            => Ok(await _quotaService.GetPoliciesAsync());

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("policies/{id:int}")]
        public async Task<IActionResult> UpdatePolicy(int id, LeavePolicyUpdateDto dto)
        {
            await _quotaService.UpdatePolicyAsync(id, dto);
            return NoContent();
        }

        [HttpGet("balances/me")]
        public async Task<ActionResult<LeaveBalanceDto>> GetMyBalance([FromQuery] int? year = null)
            => Ok(await _quotaService.GetMyBalanceAsync(year ?? VietnamTimeHelper.Today.Year));

        [Authorize(Policy = "AdminOrHR")]
        [HttpGet("balances")]
        public async Task<ActionResult<List<LeaveBalanceDto>>> GetAllBalances(
            [FromQuery] int? year = null,
            [FromQuery] int? departmentId = null,
            [FromQuery] string? staffGroup = null,
            [FromQuery] string? searchTerm = null)
            => Ok(await _quotaService.GetAllBalancesAsync(year ?? VietnamTimeHelper.Today.Year, departmentId, staffGroup, searchTerm));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPost("balances/adjust")]
        public async Task<ActionResult<LeaveBalanceDto>> AdjustBalance(LeaveBalanceAdjustDto dto)
            => Ok(await _quotaService.AdjustBalanceAsync(dto));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPost("balances/initialize")]
        public async Task<IActionResult> InitializeBalances([FromQuery] int year)
        {
            var count = await _quotaService.InitializeYearForAllAsync(year);
            return Ok(new { initializedCount = count, message = $"Đã khởi tạo/đồng bộ hạn mức phép năm {year} cho {count} nhân viên." });
        }

        [HttpGet("balances/histories")]
        public async Task<ActionResult<List<LeaveBalanceHistoryDto>>> GetBalanceHistories(
            [FromQuery] int? employeeId = null,
            [FromQuery] int? year = null)
            => Ok(await _quotaService.GetHistoriesAsync(employeeId, year));
    }
}

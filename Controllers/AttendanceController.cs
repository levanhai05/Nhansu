using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Attendance;
using QLNhanSu.DTOs.Common;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AttendanceController : ControllerBase
    {
        private readonly IAttendanceService _service;

        public AttendanceController(IAttendanceService service)
        {
            _service = service;
        }

        [HttpGet("today-status")]
        public async Task<ActionResult<TodayAttendanceStatusDto>> GetTodayStatus()
            => Ok(await _service.GetTodayStatusAsync());

        // POST api/attendance/check-in
        [HttpPost("check-in")]
        public async Task<ActionResult<AttendanceDto>> CheckIn([FromBody] CheckInRequestDto? dto = null)
        {
            return Ok(await _service.CheckInAsync(dto));
        }

        // POST api/attendance/check-out
        [HttpPost("check-out")]
        public async Task<ActionResult<AttendanceDto>> CheckOut([FromBody] CheckOutRequestDto? dto = null)
        {
            return Ok(await _service.CheckOutAsync(dto));
        }

        // GET api/attendance/me?year=2026&month=11
        [HttpGet("me")]
        public async Task<ActionResult<AttendanceSummaryDto>> GetMine(
            [FromQuery] int year,
            [FromQuery] int month)
        {
            return Ok(await _service.GetMyMonthAsync(year, month));
        }

        // GET api/attendance/monthly?year=2026&month=11
        [Authorize(Policy = "AdminOrHR")]
        [HttpGet("monthly")]
        public async Task<ActionResult<AttendanceSummaryDto>> GetMonthly(
            [FromQuery] int year,
            [FromQuery] int month)
        {
            return Ok(await _service.GetAllMonthAsync(year, month));
        }

        [HttpGet("history")]
        public async Task<ActionResult<PagedResult<AttendanceDto>>> GetHistory([FromQuery] AttendanceHistoryQueryDto query)
            => Ok(await _service.GetHistoryAsync(query));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPost("exceptions")]
        public async Task<ActionResult<AttendanceDto>> CreateException(AttendanceExceptionCreateDto dto)
            => Ok(await _service.CreateExceptionAsync(dto));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}")]
        public async Task<ActionResult<AttendanceDto>> UpdateManual(int id, AttendanceManualUpdateDto dto)
            => Ok(await _service.UpdateManualAsync(id, dto));

        [HttpGet("{id:int}/audits")]
        public async Task<ActionResult<List<AttendanceAuditLogDto>>> GetAudits(int id)
            => Ok(await _service.GetAuditLogsAsync(id));
    }
}

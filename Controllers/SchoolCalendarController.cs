using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Calendar;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/school-calendar")]
    public class SchoolCalendarController : ControllerBase
    {
        private readonly ISchoolCalendarService _service;

        public SchoolCalendarController(ISchoolCalendarService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<SchoolCalendarEventDto>>> GetEvents([FromQuery] SchoolCalendarQueryDto query)
            => Ok(await _service.GetEventsAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<SchoolCalendarEventDto>> GetById(int id)
            => Ok(await _service.GetEventByIdAsync(id));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPost]
        public async Task<ActionResult<SchoolCalendarEventDto>> Create(SchoolCalendarEventCreateDto dto)
        {
            var created = await _service.CreateEventAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SchoolCalendarEventCreateDto dto)
        {
            await _service.UpdateEventAsync(id, dto);
            return NoContent();
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteEventAsync(id);
            return NoContent();
        }

        [HttpGet("periods")]
        public async Task<ActionResult<List<ClassPeriodDto>>> GetPeriods([FromQuery] bool includeInactive = false)
            => Ok(await _service.GetPeriodsAsync(includeInactive));

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("periods/{id:int}")]
        public async Task<IActionResult> UpdatePeriod(int id, ClassPeriodUpdateDto dto)
        {
            await _service.UpdatePeriodAsync(id, dto);
            return NoContent();
        }
    }
}

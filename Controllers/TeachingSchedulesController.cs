using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/teaching-schedules")]
    public class TeachingSchedulesController : ControllerBase
    {
        private readonly ITeachingScheduleService _service;

        public TeachingSchedulesController(ITeachingScheduleService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<TeachingScheduleDto>>> GetAll([FromQuery] TeachingScheduleQueryDto query)
            => Ok(await _service.GetAllAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<TeachingScheduleDto>> GetById(int id)
            => Ok(await _service.GetByIdAsync(id));

        [Authorize(Policy = "AdminOrHR")]
        [HttpPost]
        public async Task<ActionResult<TeachingScheduleDto>> Create(TeachingScheduleCreateDto dto)
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, TeachingScheduleCreateDto dto)
        {
            await _service.UpdateAsync(id, dto);
            return NoContent();
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            await _service.ApproveAsync(id);
            return NoContent();
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, [FromQuery] string? note = null)
        {
            await _service.CancelAsync(id, note);
            return NoContent();
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}

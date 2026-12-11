using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Common;
using QLNhanSu.DTOs.Teaching;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/makeup-schedules")]
    public class MakeupSchedulesController : ControllerBase
    {
        private readonly IMakeupScheduleService _service;

        public MakeupSchedulesController(IMakeupScheduleService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<PagedResult<MakeupScheduleDto>>> GetAll([FromQuery] MakeupScheduleQueryDto query)
            => Ok(await _service.GetAllAsync(query));

        [HttpGet("{id:int}")]
        public async Task<ActionResult<MakeupScheduleDto>> GetById(int id)
            => Ok(await _service.GetByIdAsync(id));

        [HttpGet("{id:int}/histories")]
        public async Task<ActionResult<List<MakeupScheduleHistoryDto>>> GetHistories(int id)
            => Ok(await _service.GetHistoriesAsync(id));

        [HttpPost]
        public async Task<ActionResult<MakeupScheduleDto>> Create(MakeupScheduleCreateDto dto)
        {
            var created = await _service.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, MakeupScheduleCreateDto dto)
        {
            await _service.UpdateAsync(id, dto);
            return NoContent();
        }

        [Authorize(Policy = "AdminOrHR")]
        [HttpPut("{id:int}/decision")]
        public async Task<IActionResult> Decide(int id, MakeupScheduleDecisionDto dto)
        {
            await _service.DecideAsync(id, dto);
            return NoContent();
        }

        [HttpPut("{id:int}/cancel")]
        public async Task<IActionResult> Cancel(int id, [FromQuery] string? note = null)
        {
            await _service.CancelAsync(id, note);
            return NoContent();
        }
    }
}

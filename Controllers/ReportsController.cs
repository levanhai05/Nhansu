using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Reports;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _service;

        public ReportsController(IReportService service) => _service = service;

        [HttpGet]
        public async Task<ActionResult<ComprehensiveReportDto>> GetComprehensive([FromQuery] ReportQueryDto query)
            => Ok(await _service.GetComprehensiveReportAsync(query));

        [Authorize(Policy = "AdminOrHR")]
        [HttpGet("export-excel")]
        public async Task<IActionResult> ExportExcel([FromQuery] ReportQueryDto query)
        {
            var (content, fileName) = await _service.ExportExcelAsync(query);
            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
    }
}

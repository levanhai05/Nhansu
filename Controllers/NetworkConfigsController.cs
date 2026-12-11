using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QLNhanSu.DTOs.Calendar;
using QLNhanSu.Services;

namespace QLNhanSu.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/network-configs")]
    public class NetworkConfigsController : ControllerBase
    {
        private readonly INetworkVerificationService _service;

        public NetworkConfigsController(INetworkVerificationService service) => _service = service;

        [Authorize(Policy = "AdminOrHR")]
        [HttpGet]
        public async Task<ActionResult<List<SchoolNetworkConfigDto>>> GetAll([FromQuery] bool includeInactive = true)
            => Ok(await _service.GetConfigsAsync(includeInactive));

        [HttpGet("verify-current")]
        public async Task<ActionResult<NetworkStatusResponseDto>> VerifyCurrent()
            => Ok(await _service.VerifyCurrentRequestAsync());

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        public async Task<ActionResult<SchoolNetworkConfigDto>> Create(SchoolNetworkConfigCreateDto dto)
            => Ok(await _service.CreateConfigAsync(dto));

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SchoolNetworkConfigCreateDto dto)
        {
            await _service.UpdateConfigAsync(id, dto);
            return NoContent();
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("{id:int}/active")]
        public async Task<IActionResult> ToggleActive(int id, [FromQuery] bool isActive)
        {
            await _service.ToggleActiveAsync(id, isActive);
            return NoContent();
        }

        /// <summary>Endpoint cho hệ thống RADIUS / Captive Portal nội bộ đăng ký phiên mạng (xác thực bằng GatewaySharedSecret đã hash).</summary>
        [AllowAnonymous]
        [HttpPost("radius-sessions")]
        public async Task<IActionResult> RegisterRadiusSession(RadiusSessionRegisterDto dto)
        {
            var token = await _service.RegisterRadiusSessionAsync(dto);
            return Ok(new { sessionToken = token });
        }

        /// <summary>Admin phát hành thử token cổng xác thực nội bộ (dùng để kiểm thử luồng X-Campus-Network-Token).</summary>
        [Authorize(Policy = "AdminOnly")]
        [HttpPost("{id:int}/issue-gateway-token")]
        public async Task<IActionResult> IssueGatewayToken(int id)
        {
            var (token, expiresAtUtc) = await _service.IssueSignedGatewayTokenForAdminTestAsync(id);
            return Ok(new { token, expiresAtUtc });
        }
    }
}

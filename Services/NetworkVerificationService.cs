using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using QLNhanSu.DTOs.Calendar;
using QLNhanSu.Exceptions;
using QLNhanSu.Models;
using QLNhanSu.Repositories;
using QLNhanSu.Settings;

namespace QLNhanSu.Services
{
    public interface INetworkVerificationService
    {
        Task<List<SchoolNetworkConfigDto>> GetConfigsAsync(bool includeInactive = true);
        Task<SchoolNetworkConfigDto> CreateConfigAsync(SchoolNetworkConfigCreateDto dto);
        Task UpdateConfigAsync(int id, SchoolNetworkConfigCreateDto dto);
        Task ToggleActiveAsync(int id, bool isActive);
        Task<string> RegisterRadiusSessionAsync(RadiusSessionRegisterDto dto);
        Task<NetworkStatusResponseDto> VerifyCurrentRequestAsync(int? employeeId = null, int? userId = null);
        Task<(string Token, DateTime ExpiresAtUtc)> IssueSignedGatewayTokenForAdminTestAsync(int networkConfigId);
    }

    public class NetworkVerificationService : INetworkVerificationService
    {
        private readonly INetworkConfigRepository _repo;
        private readonly IHttpContextAccessor _http;
        private readonly NetworkVerificationSettings _settings;
        private readonly IHostEnvironment _env;
        private readonly CurrentUserService _current;
        private readonly ILogger<NetworkVerificationService> _logger;

        public NetworkVerificationService(
            INetworkConfigRepository repo,
            IHttpContextAccessor http,
            IOptions<NetworkVerificationSettings> options,
            IHostEnvironment env,
            CurrentUserService current,
            ILogger<NetworkVerificationService> logger)
        {
            _repo = repo;
            _http = http;
            _settings = options.Value;
            _env = env;
            _current = current;
            _logger = logger;
        }

        public async Task<List<SchoolNetworkConfigDto>> GetConfigsAsync(bool includeInactive = true)
        {
            var actor = await _current.GetAsync();
            if (actor.Role is not ("Admin" or "HR"))
                throw new AppException("Bạn không có quyền xem cấu hình mạng trường.", 403);

            var items = await _repo.GetAllAsync(includeInactive);
            return items.Select(ToDto).ToList();
        }

        public async Task<SchoolNetworkConfigDto> CreateConfigAsync(SchoolNetworkConfigCreateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được cấu hình mạng Wi-Fi trường.", 403);

            ValidateSubnets(dto.AllowedSubnets);

            byte[]? hash = null;
            byte[]? salt = null;
            if (!string.IsNullOrWhiteSpace(dto.NetworkSecret))
            {
                PasswordHashing.Create(dto.NetworkSecret.Trim(), out hash, out salt);
            }

            var entity = new SchoolNetworkConfig
            {
                Name = dto.Name.Trim(),
                SsidDisplay = string.IsNullOrWhiteSpace(dto.SsidDisplay) ? null : dto.SsidDisplay.Trim(),
                AllowedSubnets = dto.AllowedSubnets.Trim(),
                VerificationMethod = dto.VerificationMethod.Trim(),
                SecretHash = hash,
                SecretSalt = salt,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                IsActive = dto.IsActive,
                CreatedAtUtc = DateTime.UtcNow
            };

            await _repo.AddAsync(entity);
            await _repo.SaveChangesAsync();
            return ToDto(entity);
        }

        public async Task UpdateConfigAsync(int id, SchoolNetworkConfigCreateDto dto)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được cập nhật cấu hình mạng Wi-Fi trường.", 403);

            ValidateSubnets(dto.AllowedSubnets);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy cấu hình mạng Id = {id}.");

            entity.Name = dto.Name.Trim();
            entity.SsidDisplay = string.IsNullOrWhiteSpace(dto.SsidDisplay) ? null : dto.SsidDisplay.Trim();
            entity.AllowedSubnets = dto.AllowedSubnets.Trim();
            entity.VerificationMethod = dto.VerificationMethod.Trim();
            entity.Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim();
            entity.IsActive = dto.IsActive;
            entity.UpdatedAtUtc = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(dto.NetworkSecret))
            {
                PasswordHashing.Create(dto.NetworkSecret.Trim(), out var hash, out var salt);
                entity.SecretHash = hash;
                entity.SecretSalt = salt;
            }

            await _repo.SaveChangesAsync();
        }

        public async Task ToggleActiveAsync(int id, bool isActive)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được thay đổi trạng thái mạng.", 403);

            var entity = await _repo.GetByIdAsync(id)
                ?? throw new NotFoundException($"Không tìm thấy cấu hình mạng Id = {id}.");

            entity.IsActive = isActive;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            await _repo.SaveChangesAsync();
        }

        public async Task<string> RegisterRadiusSessionAsync(RadiusSessionRegisterDto dto)
        {
            var config = await _repo.GetByIdAsync(dto.NetworkConfigId)
                ?? throw new NotFoundException("Không tìm thấy cấu hình mạng.");

            if (!config.IsActive)
                throw new BadRequestException("Cấu hình mạng đã ngừng hoạt động.");

            if (config.SecretHash == null || config.SecretSalt == null ||
                !PasswordHashing.Verify(dto.GatewaySharedSecret, config.SecretHash, config.SecretSalt, out _))
            {
                throw new UnauthorizedException("GatewaySharedSecret không hợp lệ.");
            }

            var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

            await _repo.AddRadiusSessionAsync(new RadiusNetworkSession
            {
                NetworkConfigId = config.Id,
                EmployeeId = dto.EmployeeId,
                UserId = dto.UserId,
                ClientIp = string.IsNullOrWhiteSpace(dto.ClientIp) ? null : dto.ClientIp.Trim(),
                GatewayNode = string.IsNullOrWhiteSpace(dto.GatewayNode) ? null : dto.GatewayNode.Trim(),
                SessionTokenHash = tokenHash,
                IssuedAtUtc = DateTime.UtcNow,
                ExpiresAtUtc = DateTime.UtcNow.AddSeconds(dto.TtlSeconds),
                IsRevoked = false
            });
            await _repo.SaveChangesAsync();
            return rawToken;
        }

        public async Task<(string Token, DateTime ExpiresAtUtc)> IssueSignedGatewayTokenForAdminTestAsync(int networkConfigId)
        {
            var actor = await _current.GetAsync();
            if (actor.Role != "Admin")
                throw new AppException("Chỉ Admin được phát hành token kiểm thử cổng xác thực nội bộ.", 403);

            var config = await _repo.GetByIdAsync(networkConfigId)
                ?? throw new NotFoundException("Không tìm thấy cấu hình mạng.");
            if (!config.IsActive)
                throw new BadRequestException("Cấu hình mạng đang ngừng hoạt động.");
            if (string.IsNullOrWhiteSpace(_settings.GatewaySigningKey))
                throw new BadRequestException("Chưa cấu hình GatewaySigningKey trong hệ thống.");

            var ctx = _http.HttpContext;
            var clientIp = ResolveTrustedClientIp(ctx) ?? "unknown";
            var exp = DateTimeOffset.UtcNow.AddSeconds(_settings.TokenValiditySeconds).ToUnixTimeSeconds();
            var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
            var payload = $"{config.Id}|{exp}|{clientIp}|{nonce}";
            var sig = ComputeHmac(payload, _settings.GatewaySigningKey);
            var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{payload}|{sig}"));
            return (token, DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime);
        }

        public async Task<NetworkStatusResponseDto> VerifyCurrentRequestAsync(int? employeeId = null, int? userId = null)
        {
            var ctx = _http.HttpContext;
            var clientIp = ResolveTrustedClientIp(ctx);

            // Tuyệt đối không tin cậy SSID do trình duyệt gửi lên
            if (ctx != null &&
                (ctx.Request.Headers.ContainsKey("X-Wifi-Ssid") || ctx.Request.Headers.ContainsKey("X-Client-Ssid")))
            {
                _logger.LogWarning("Rejected/ignored untrusted client-supplied SSID header from IP={ClientIp}", clientIp);
            }

            var activeConfigs = await _repo.GetAllAsync(includeInactive: false);
            const string infraNote =
                "Trình duyệt không thể đọc Wi-Fi SSID thật. Trong môi trường thực tế cần triển khai Wi-Fi doanh nghiệp (802.1X/RADIUS) hoặc Captive Portal/Internal Gateway cấp X-Campus-Network-Token (HMAC-SHA256) hoặc phiên RADIUS.";

            // 1. Kiểm tra Campus Gateway Signed Token (X-Campus-Network-Token)
            var gatewayToken = ctx?.Request.Headers["X-Campus-Network-Token"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(gatewayToken) && !string.IsNullOrWhiteSpace(_settings.GatewaySigningKey))
            {
                if (TryValidateGatewayToken(gatewayToken, clientIp, activeConfigs, out var matchedConfig))
                {
                    return new NetworkStatusResponseDto
                    {
                        IsVerified = true,
                        EnforcementMode = _settings.EnforcementMode,
                        VerificationSource = "CampusGatewayToken",
                        Message = $"Xác thực mạng trường thành công qua cổng xác thực ({matchedConfig.Name}).",
                        ClientIp = clientIp,
                        MatchedNetworkConfigId = matchedConfig.Id,
                        MatchedNetworkName = matchedConfig.Name,
                        RequiresProductionInfrastructure = false,
                        InfrastructureNote = infraNote
                    };
                }
            }

            // 2. Kiểm tra RADIUS / NAC Session Token (X-Radius-Session-Token)
            var radiusToken = ctx?.Request.Headers["X-Radius-Session-Token"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(radiusToken))
            {
                var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(radiusToken.Trim())));
                var session = await _repo.GetValidRadiusSessionAsync(tokenHash, DateTime.UtcNow);
                if (session != null &&
                    (!session.EmployeeId.HasValue || session.EmployeeId == employeeId) &&
                    (!session.UserId.HasValue || session.UserId == userId) &&
                    (string.IsNullOrEmpty(session.ClientIp) || session.ClientIp == clientIp))
                {
                    return new NetworkStatusResponseDto
                    {
                        IsVerified = true,
                        EnforcementMode = _settings.EnforcementMode,
                        VerificationSource = "RadiusSession",
                        Message = $"Xác thực mạng trường thành công qua phiên RADIUS ({session.NetworkConfig?.Name}).",
                        ClientIp = clientIp,
                        MatchedNetworkConfigId = session.NetworkConfigId,
                        MatchedNetworkName = session.NetworkConfig?.Name,
                        RequiresProductionInfrastructure = false,
                        InfrastructureNote = infraNote
                    };
                }
            }

            // 3. Kiểm tra Trusted Subnet (chỉ khi EnforcementMode == TrustedSubnetOrGateway)
            if (string.Equals(_settings.EnforcementMode, "TrustedSubnetOrGateway", StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(clientIp) &&
                IPAddress.TryParse(clientIp, out var parsedIp))
            {
                foreach (var cfg in activeConfigs.Where(c => c.VerificationMethod == "TrustedSubnet" || !string.IsNullOrWhiteSpace(c.AllowedSubnets)))
                {
                    if (IsIpInAnyCidr(parsedIp, cfg.AllowedSubnets))
                    {
                        return new NetworkStatusResponseDto
                        {
                            IsVerified = true,
                            EnforcementMode = _settings.EnforcementMode,
                            VerificationSource = "CampusSubnet",
                            Message = $"Xác thực dải mạng nội bộ ({cfg.Name}, IP {clientIp}). Lưu ý: nên kết hợp RADIUS/Gateway Token trong sản xuất.",
                            ClientIp = clientIp,
                            MatchedNetworkConfigId = cfg.Id,
                            MatchedNetworkName = cfg.Name,
                            RequiresProductionInfrastructure = true,
                            InfrastructureNote = infraNote
                        };
                    }
                }
            }

            // 4. Development Bypass (chỉ cho phép ở môi trường Development khi cấu hình tường minh)
            if (_env.IsDevelopment() &&
                _settings.AllowDevelopmentBypass &&
                string.Equals(_settings.EnforcementMode, "DevelopmentBypass", StringComparison.OrdinalIgnoreCase))
            {
                return new NetworkStatusResponseDto
                {
                    IsVerified = true,
                    EnforcementMode = _settings.EnforcementMode,
                    VerificationSource = "DevLocalhost",
                    Message = "Đang chạy chế độ DevelopmentBypass (localhost). Không đại diện cho xác thực Wi-Fi trường thật.",
                    ClientIp = clientIp,
                    MatchedNetworkConfigId = activeConfigs.FirstOrDefault()?.Id,
                    MatchedNetworkName = activeConfigs.FirstOrDefault()?.Name ?? "Dev Localhost",
                    RequiresProductionInfrastructure = true,
                    InfrastructureNote = infraNote
                };
            }

            return new NetworkStatusResponseDto
            {
                IsVerified = false,
                EnforcementMode = _settings.EnforcementMode,
                VerificationSource = "Unverified",
                Message = "Thiết bị chưa được xác thực đang kết nối mạng Wi-Fi nội bộ của nhà trường. Không thể chấm công từ mạng ngoài.",
                ClientIp = clientIp,
                RequiresProductionInfrastructure = true,
                InfrastructureNote = infraNote
            };
        }

        private bool TryValidateGatewayToken(
            string token,
            string? clientIp,
            List<SchoolNetworkConfig> activeConfigs,
            out SchoolNetworkConfig matched)
        {
            matched = null!;
            try
            {
                var raw = Encoding.UTF8.GetString(Convert.FromBase64String(token.Trim()));
                var parts = raw.Split('|');
                if (parts.Length != 5) return false;

                if (!int.TryParse(parts[0], out var cfgId)) return false;
                if (!long.TryParse(parts[1], out var expUnix)) return false;

                var tokenIp = parts[2];
                var nonce = parts[3];
                var providedSig = parts[4];

                var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (expUnix < nowUnix || expUnix > nowUnix + _settings.TokenValiditySeconds + 60)
                    return false;

                if (!string.IsNullOrEmpty(tokenIp) && tokenIp != "unknown" &&
                    !string.IsNullOrEmpty(clientIp) && !string.Equals(tokenIp, clientIp, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var payload = $"{cfgId}|{expUnix}|{tokenIp}|{nonce}";
                var expectedSig = ComputeHmac(payload, _settings.GatewaySigningKey);
                var expectedBytes = Encoding.UTF8.GetBytes(expectedSig);
                var providedBytes = Encoding.UTF8.GetBytes(providedSig);
                if (expectedBytes.Length != providedBytes.Length ||
                    !CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes))
                {
                    return false;
                }

                var cfg = activeConfigs.FirstOrDefault(c => c.Id == cfgId);
                if (cfg == null) return false;

                matched = cfg;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ComputeHmac(string payload, string key)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
            return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(payload)));
        }

        private string? ResolveTrustedClientIp(HttpContext? ctx)
        {
            if (ctx == null) return null;
            var remoteIp = ctx.Connection.RemoteIpAddress?.ToString();

            // Chỉ tin X-Forwarded-For nếu request đến từ Trusted Proxy (vd: NhansuFE BFF hoặc Nginx nội bộ)
            if (!string.IsNullOrWhiteSpace(remoteIp) &&
                _settings.TrustedProxies.Any(p => string.Equals(p, remoteIp, StringComparison.OrdinalIgnoreCase)))
            {
                var forwarded = ctx.Request.Headers["X-Forwarded-For"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(forwarded))
                {
                    var firstIp = forwarded.Split(',')[0].Trim();
                    if (IPAddress.TryParse(firstIp, out _))
                        return firstIp;
                }
            }

            return remoteIp;
        }

        private static void ValidateSubnets(string subnets)
        {
            if (string.IsNullOrWhiteSpace(subnets)) return;
            foreach (var item in subnets.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!TryParseCidr(item, out _, out _))
                    throw new BadRequestException($"Định dạng subnet/CIDR không hợp lệ: '{item}'. Ví dụ hợp lệ: 10.10.0.0/16.");
            }
        }

        private static bool IsIpInAnyCidr(IPAddress ip, string subnets)
        {
            if (string.IsNullOrWhiteSpace(subnets)) return false;
            foreach (var cidr in subnets.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (TryParseCidr(cidr, out var network, out var prefixLength) && IsInSubnet(ip, network, prefixLength))
                    return true;
            }
            return false;
        }

        private static bool TryParseCidr(string cidr, out IPAddress network, out int prefixLength)
        {
            network = IPAddress.None;
            prefixLength = 32;
            var parts = cidr.Split('/');
            if (parts.Length is < 1 or > 2) return false;
            if (!IPAddress.TryParse(parts[0].Trim(), out var parsed)) return false;
            network = parsed;
            if (parts.Length == 1)
            {
                prefixLength = parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
                return true;
            }
            if (!int.TryParse(parts[1].Trim(), out prefixLength)) return false;
            int max = parsed.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 32 : 128;
            return prefixLength >= 0 && prefixLength <= max;
        }

        private static bool IsInSubnet(IPAddress address, IPAddress network, int prefixLength)
        {
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (network.IsIPv4MappedToIPv6) network = network.MapToIPv4();
            if (address.AddressFamily != network.AddressFamily) return false;

            var addrBytes = address.GetAddressBytes();
            var netBytes = network.GetAddressBytes();
            int fullBytes = prefixLength / 8;
            int remBits = prefixLength % 8;

            for (int i = 0; i < fullBytes; i++)
            {
                if (addrBytes[i] != netBytes[i]) return false;
            }
            if (remBits > 0)
            {
                byte mask = (byte)(0xFF << (8 - remBits));
                if ((addrBytes[fullBytes] & mask) != (netBytes[fullBytes] & mask))
                    return false;
            }
            return true;
        }

        private static SchoolNetworkConfigDto ToDto(SchoolNetworkConfig x) => new()
        {
            Id = x.Id,
            Name = x.Name,
            SsidDisplay = x.SsidDisplay,
            AllowedSubnets = x.AllowedSubnets,
            VerificationMethod = x.VerificationMethod,
            HasSecretConfigured = x.SecretHash != null && x.SecretHash.Length > 0,
            Description = x.Description,
            IsActive = x.IsActive,
            CreatedAtUtc = x.CreatedAtUtc,
            UpdatedAtUtc = x.UpdatedAtUtc
        };
    }
}

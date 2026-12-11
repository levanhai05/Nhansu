using System.ComponentModel.DataAnnotations;

namespace QLNhanSu.Settings
{
    /// <summary>
    /// Cấu hình xác thực mạng nội bộ / Wi-Fi trường cho chức năng chấm công.
    /// Không tin cậy SSID do trình duyệt gửi lên; chỉ xác thực qua token cổng mạng/RADIUS hoặc proxy tin cậy.
    /// </summary>
    public class NetworkVerificationSettings
    {
        public const string SectionName = "NetworkVerification";

        /// <summary>
        /// Chế độ xác thực: StrictGatewayToken, TrustedSubnetOrGateway, DevelopmentBypass.
        /// Ở môi trường Production tuyệt đối dùng StrictGatewayToken hoặc TrustedSubnetOrGateway.
        /// </summary>
        [Required]
        public string EnforcementMode { get; set; } = "StrictGatewayToken";

        /// <summary>
        /// Chỉ cho phép bỏ qua kiểm tra hạ tầng mạng khi đang chạy Development và cờ này = true.
        /// </summary>
        public bool AllowDevelopmentBypass { get; set; } = false;

        /// <summary>
        /// Danh sách IP của reverse proxy / BFF tin cậy được phép truyền X-Forwarded-For (vd: 127.0.0.1, ::1).
        /// </summary>
        public string[] TrustedProxies { get; set; } = new[] { "127.0.0.1", "::1" };

        /// <summary>
        /// Khóa HMAC-SHA256 dùng để xác thực token do Captive Portal / Campus Auth Gateway cấp (nên lưu trong User Secrets / Env ở Production).
        /// </summary>
        public string GatewaySigningKey { get; set; } = string.Empty;

        /// <summary>
        /// Thời hạn hiệu lực của token mạng từ cổng xác thực (giây).
        /// </summary>
        [Range(30, 86400)]
        public int TokenValiditySeconds { get; set; } = 300;
    }
}

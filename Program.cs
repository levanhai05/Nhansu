using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QLNhanSu.Data;
using QLNhanSu.Middleware;
using QLNhanSu.Models;
using QLNhanSu.Repositories;
using QLNhanSu.Services;
using QLNhanSu.Settings;
using Serilog;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
// Cấu hình Serilog (đọc từ appsettings.json: Console + file Logs/log-YYYYMMDD.txt)
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));

    options.AddPolicy("AdminOrHR", policy =>
        policy.RequireRole("Admin", "HR"));

    options.AddPolicy("AllRoles", policy =>
        policy.RequireRole("Admin", "HR", "User"));
});

// Lấy chuỗi kết nối từ appsettings.json
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

// Đăng ký AppDbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Đăng ký Repository + Service cho Auth
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IFileRepository, FileRepository>();
builder.Services.AddScoped<IFileService, FileService>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<IPositionRepository, PositionRepository>();
builder.Services.AddScoped<IPositionService, PositionService>();
builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IContractService, ContractService>();
builder.Services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IWorkShiftRepository, WorkShiftRepository>();
builder.Services.AddScoped<ISchoolCalendarRepository, SchoolCalendarRepository>();
builder.Services.AddScoped<ITeachingScheduleRepository, TeachingScheduleRepository>();
builder.Services.AddScoped<IMakeupScheduleRepository, MakeupScheduleRepository>();
builder.Services.AddScoped<INetworkConfigRepository, NetworkConfigRepository>();

builder.Services.AddScoped<ILeaveQuotaService, LeaveQuotaService>();
builder.Services.AddScoped<ILeaveRequestService, LeaveRequestService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IWorkShiftService, WorkShiftService>();
builder.Services.AddScoped<ISchoolCalendarService, SchoolCalendarService>();
builder.Services.AddScoped<ITeachingScheduleService, TeachingScheduleService>();
builder.Services.AddScoped<IMakeupScheduleService, MakeupScheduleService>();
builder.Services.AddScoped<INetworkVerificationService, NetworkVerificationService>();
builder.Services.AddScoped<IReportService, ReportService>();
// Xác định người dùng đang đăng nhập và quyền sở hữu
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentUserService>();
// Options Pattern: bind + validate cấu hình ngay khi ứng dụng khởi động
builder.Services.AddOptions<JwtSettings>()
    .Bind(builder.Configuration.GetSection(JwtSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<FileSettings>()
    .Bind(builder.Configuration.GetSection(FileSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddOptions<NetworkVerificationSettings>()
    .Bind(builder.Configuration.GetSection(NetworkVerificationSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Cấu hình xác thực JWT
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var userId = context.Principal?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var tokenRole = context.Principal?
                .FindFirst(ClaimTypes.Role)?.Value;

            if (!int.TryParse(userId, out var id))
            {
                context.Fail("Invalid user ID.");
                return;
            }

            var db = context.HttpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            var user = await db.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    u => u.Id == id,
                    context.HttpContext.RequestAborted);

            if (user == null)
            {
                context.Fail("User no longer exists.");
                return;
            }

            if (string.IsNullOrWhiteSpace(tokenRole) ||
                user.Role != tokenRole)
            {
                context.Fail("User role has changed.");
                return;
            }
        }
    };
});

// TokenValidationParameters lấy từ IOptions<JwtSettings> (không đọc IConfiguration trực tiếp)
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            RoleClaimType = ClaimTypes.Role,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.SecretKey))
        };
    });

// Cấu hình Swagger (có nút Authorize)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "ProjectAPIdemo", Version = "v1" });

    // Hiển thị chú thích /// trên Swagger
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml"));

    // Định nghĩa khung nhập Token
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập trực tiếp chuỗi Token thu được sau khi Login."
    });

    // Áp dụng khung nhập Token cho toàn bộ API
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Cấu hình CORS: chỉ cho phép các origin Frontend khai báo trong appsettings.json (Cors:AllowedOrigins)
const string CorsPolicyName = "AllowFrontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicyName, policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()   // cho phép header Authorization: Bearer <token>
              .AllowAnyMethod();  // GET, POST, PUT, DELETE, OPTIONS (preflight)
    });
});

var app = builder.Build();

// Giữ migration database độc lập với seed tài khoản mẫu.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Chỉ seed tài khoản trong Development và khi được bật rõ ràng.
    if (app.Environment.IsDevelopment() &&
        app.Configuration.GetValue<bool>("SeedUsers:Enabled"))
    {
        const int TotalUsers = 500;
        var adminPassword = app.Configuration["SeedUsers:AdminPassword"];
        var demoPassword = app.Configuration["SeedUsers:DemoPassword"];

        if (string.IsNullOrWhiteSpace(adminPassword) || adminPassword.Length < 12 ||
            string.IsNullOrWhiteSpace(demoPassword) || demoPassword.Length < 12 ||
            adminPassword == demoPassword)
        {
            throw new InvalidOperationException(
                "SeedUsers requires two distinct passwords of at least 12 characters in User Secrets or environment variables.");
        }

        var existing = db.Users.AsNoTracking()
            .Select(u => new { u.Username, u.Email }).ToList();
        var usernames = new HashSet<string>(existing.Select(u => u.Username), StringComparer.OrdinalIgnoreCase);
        var emails = new HashSet<string>(existing.Select(u => u.Email), StringComparer.OrdinalIgnoreCase);

       void AddIfMissing(string username, string email, string role,
    string password, DateTime createdAt)
{
    // Không ghi đè tài khoản đã tồn tại
    if (usernames.Contains(username) || emails.Contains(email))
        return;

    // Sử dụng PBKDF2 để bảo mật mật khẩu
    PasswordHashing.Create(password,
        out var passwordHash,
        out var passwordSalt);

    db.Users.Add(new User
    {
        Username = username,
        Email = email,
        Role = role,
        PasswordSalt = passwordSalt,
        PasswordHash = passwordHash,
        CreatedAt = createdAt
    });

    usernames.Add(username);
    emails.Add(email);
}

        AddIfMissing("admin", "admin@example.com", "Admin", adminPassword, DateTime.UtcNow);
        AddIfMissing("hr01", "hr01@example.com", "HR", demoPassword, DateTime.UtcNow);

        var rnd = new Random(42);
        for (int i = 1; i <= TotalUsers - 2; i++)
        {
            AddIfMissing($"user{i:D2}", $"user{i:D2}@example.com", "User",
                demoPassword, DateTime.UtcNow.AddDays(-rnd.Next(0, 365)));
        }

        db.SaveChanges();
    }
}

// Logging ngoài cùng để ghi đúng status code sau khi ExceptionHandling đã set response lỗi
app.UseRequestLogging();
app.UseExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS phải đặt trước Authentication/Authorization để preflight (OPTIONS) không bị chặn 401
app.UseCors(CorsPolicyName);

// Xác thực JWT trước khi kiểm tra quyền
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();


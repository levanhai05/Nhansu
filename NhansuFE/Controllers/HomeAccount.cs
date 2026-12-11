using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;
namespace NhansuFE.Controllers;

[Roles]
public class HomeController(ApiClient api) : Controller {
  async Task<string> Try(Func<Task<string>> f) { try { return await f(); } catch (ApiException e) when (e.Status != 401) { return "—"; } }
  public async Task<IActionResult> Index() {
    var role = HttpContext.Session.GetString("role");
    var staffGroup = HttpContext.Session.GetString("staffGroup");
    if (string.IsNullOrEmpty(staffGroup)) {
      try {
        var me = await api.Get<Employee>("/api/employees/me");
        staffGroup = me.StaffGroup;
        HttpContext.Session.SetString("staffGroup", staffGroup);
        HttpContext.Session.SetInt32("employeeId", me.Id);
      } catch { }
    }

    var stats = new List<Stat>();
    if (role is "Admin" or "HR") {
      stats.Add(new("Nhân viên", await Try(async () => (await api.Get<Paged<Employee>>("/api/employees?pageSize=1")).TotalCount.ToString()), "primary", "people", "/Employees"));
      stats.Add(new("Lịch giảng dạy", await Try(async () => (await api.Get<Paged<TeachingScheduleVm>>("/api/teaching-schedules?pageSize=1")).TotalCount.ToString()), "info", "journal-bookmark", "/TeachingSchedules"));
      stats.Add(new("Dạy bù chờ duyệt", await Try(async () => (await api.Get<Paged<MakeupScheduleVm>>("/api/makeup-schedules?status=Pending&pageSize=1")).TotalCount.ToString()), "warning", "arrow-repeat", "/MakeupSchedules?status=Pending"));
      stats.Add(new("Đơn nghỉ chờ duyệt", await Try(async () => (await api.Get<Paged<LeaveRequestVm>>("/api/leaverequests?status=Pending&pageSize=1")).TotalCount.ToString()), "danger", "calendar-check", "/LeaveRequests?status=Pending"));
      stats.Add(new("Hợp đồng", await Try(async () => (await api.Get<Paged<Contract>>("/api/contracts?pageSize=1")).TotalCount.ToString()), "secondary", "file-earmark-text", "/Contracts"));
      stats.Add(new("Tài khoản", await Try(async () => (await api.Get<Paged<AppUser>>("/api/users?pageSize=1")).TotalCount.ToString()), "dark", "person-gear", "/Users"));
    } else {
      stats.Add(new("Phép năm còn lại", await Try(async () => $"{(await api.Get<LeaveBalanceVm>("/api/leaverequests/balances/me")).RemainingDays:0.##} ngày"), "success", "calendar-heart", "/LeaveRequests/MyBalance"));
      stats.Add(new("Đơn nghỉ của tôi", await Try(async () => (await api.Get<Paged<LeaveRequestVm>>("/api/leaverequests?pageSize=1")).TotalCount.ToString()), "warning", "calendar-check", "/LeaveRequests"));
      if (staffGroup == "Lecturer") {
        stats.Add(new("Lịch giảng dạy", await Try(async () => (await api.Get<Paged<TeachingScheduleVm>>("/api/teaching-schedules?pageSize=1")).TotalCount.ToString()), "primary", "journal-bookmark", "/TeachingSchedules"));
        stats.Add(new("Lịch dạy bù", await Try(async () => (await api.Get<Paged<MakeupScheduleVm>>("/api/makeup-schedules?pageSize=1")).TotalCount.ToString()), "info", "arrow-repeat", "/MakeupSchedules"));
      }
      stats.Add(new("Chấm công", "Hôm nay", "dark", "clock-history", "/Attendances"));
    }
    return View(stats);
  }
  public async Task<IActionResult> Profile() => View(await api.Get<Employee>("/api/employees/me"));

  [HttpPost]
  public async Task<IActionResult> SaveAvatar(IFormFile? avatar) {
    if (avatar == null || avatar.Length == 0) {
      TempData["Err"] = "Vui lòng chọn ảnh đại diện.";
      return RedirectToAction(nameof(Profile));
    }

    if (!avatar.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)) {
      TempData["Err"] = "Vui lòng chọn tệp hình ảnh hợp lệ.";
      return RedirectToAction(nameof(Profile));
    }

    try {
      using var stream = new MemoryStream();
      await avatar.CopyToAsync(stream);
      var id = await api.UploadFile(stream.ToArray(), avatar.FileName, avatar.ContentType);
      await api.Put($"/api/files/avatar/{id}");
      TempData["Ok"] = "Cập nhật ảnh đại diện thành công.";
    }
    catch (ApiException ex) {
      TempData["Err"] = ex.Message;
    }

    return RedirectToAction(nameof(Profile));
  }

  [HttpGet]
  public async Task<IActionResult> GetCurrentAvatar() {
    try {
      var image = await api.GetFile("/api/files/avatar");
      Response.Headers["Cache-Control"] = "no-store";
      return File(image.Content, image.ContentType);
    }
    catch (ApiException) {
      return NotFound();
    }
  }
}

public class AccountController(ApiClient api) : Controller {
  public IActionResult Login() => HttpContext.Session.GetString("token") != null ? RedirectToAction("Index", "Home") : View();
  [HttpPost]
  public async Task<IActionResult> Login(string username, string password) {
    try { await api.Login(username, password); }
    catch (ApiException e) { ViewBag.Error = e.Message; return View(); }
    return RedirectToAction("Index", "Home");
  }
  [HttpPost] public async Task<IActionResult> Logout() { await api.Logout(); return RedirectToAction("Login"); }
}

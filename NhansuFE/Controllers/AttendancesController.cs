using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class AttendancesController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;

    private static (int Year, int Month) VietnamNow()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
        catch { zone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        return (now.Year, now.Month);
    }

    private static bool ValidMonth(int year, int month)
        => year >= 2000 && year <= 2100 && month >= 1 && month <= 12;

    public async Task<IActionResult> Index(int? year, int? month)
    {
        var now = VietnamNow();
        var y = year ?? now.Year;
        var m = month ?? now.Month;

        if (!ValidMonth(y, m))
        {
            TempData["Err"] = "Tháng hoặc năm không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var data = await _api.Get<AttendanceSummaryVm>($"/api/attendance/me?year={y}&month={m}");
        data.Year = y;
        data.Month = m;

        ViewBag.IsHR = HttpContext.Session.GetString("role") is "Admin" or "HR";
        try { ViewBag.TodayStatus = await _api.Get<TodayAttendanceStatusVm>("/api/attendance/today-status"); }
        catch { ViewBag.TodayStatus = null; }
        return View(data);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int? teachingScheduleId, int? makeupScheduleId, string? note)
    {
        try
        {
            await _api.Post("/api/attendance/check-in", new { teachingScheduleId, makeupScheduleId, note });
            TempData["Ok"] = "Chấm công vào thành công.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int? attendanceRecordId)
    {
        try
        {
            await _api.Post("/api/attendance/check-out", new { attendanceRecordId });
            TempData["Ok"] = "Chấm công ra thành công.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [Roles("Admin", "HR")]
    public async Task<IActionResult> Monthly(int? year, int? month)
    {
        var now = VietnamNow();
        var y = year ?? now.Year;
        var m = month ?? now.Month;
        if (!ValidMonth(y, m))
        {
            TempData["Err"] = "Tháng hoặc năm không hợp lệ.";
            return RedirectToAction(nameof(Monthly));
        }

        var data = await _api.Get<AttendanceSummaryVm>($"/api/attendance/monthly?year={y}&month={m}");
        data.Year = y;
        data.Month = m;

        var employees = await _api.Get<Paged<Employee>>("/api/employees?isActive=true&pageSize=50");
        ViewBag.Employees = employees.Items;
        return View(data);
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateException(
        int employeeId, DateTime workDate, DateTime checkInLocal, DateTime? checkOutLocal,
        int? teachingScheduleId, int? makeupScheduleId, string reason)
    {
        try
        {
            await _api.Post("/api/attendance/exceptions", new
            {
                employeeId, workDate, checkInLocal, checkOutLocal, teachingScheduleId, makeupScheduleId, reason
            });
            TempData["Ok"] = "Đã ghi nhận chấm công ngoại lệ.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Monthly));
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateManual(int id, DateTime checkInLocal, DateTime? checkOutLocal, string reason)
    {
        try
        {
            await _api.Put($"/api/attendance/{id}", new { checkInLocal, checkOutLocal, reason });
            TempData["Ok"] = "Đã cập nhật dữ liệu chấm công.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Monthly));
    }

    public async Task<IActionResult> Audits(int id)
    {
        var logs = await _api.Get<List<AttendanceAuditLogVm>>($"/api/attendance/{id}/audits");
        ViewBag.AttendanceId = id;
        return View(logs);
    }
}

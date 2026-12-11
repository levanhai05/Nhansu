using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class SchoolHolidaysController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;
    private bool IsHr => HttpContext.Session.GetString("role") is "Admin" or "HR";

    public async Task<IActionResult> Index(int? year = null, string? eventType = null, int page = 1)
    {
        int y = year ?? DateTime.Today.Year;
        var qs = new List<string> { $"year={y}", $"pageNumber={page}", "pageSize=20", "includeInactive=true" };
        if (!string.IsNullOrWhiteSpace(eventType)) qs.Add($"eventType={Uri.EscapeDataString(eventType)}");

        var events = await _api.Get<Paged<SchoolCalendarEventVm>>("/api/school-calendar?" + string.Join("&", qs));
        var periods = await _api.Get<List<ClassPeriodVm>>("/api/school-calendar/periods?includeInactive=true");

        ViewBag.Year = y;
        ViewBag.EventType = eventType;
        ViewBag.Periods = periods;
        ViewBag.IsHR = IsHr;
        ViewBag.IsAdmin = HttpContext.Session.GetString("role") == "Admin";
        return View(events);
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SchoolCalendarEventFormVm vm)
    {
        try
        {
            await _api.Post("/api/school-calendar", vm);
            TempData["Ok"] = "Đã thêm lịch nghỉ / sự kiện nhà trường.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { year = vm.Year });
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int year)
    {
        try
        {
            await _api.Delete($"/api/school-calendar/{id}");
            TempData["Ok"] = "Đã xóa sự kiện lịch nhà trường.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index), new { year });
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdatePeriod(int id, string label, TimeSpan startTime, TimeSpan endTime, int graceMinutes, bool isActive = true)
    {
        try
        {
            await _api.Put($"/api/school-calendar/periods/{id}", new { label, startTime, endTime, graceMinutes, isActive });
            TempData["Ok"] = "Đã cập nhật khung giờ tiết học.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }
}

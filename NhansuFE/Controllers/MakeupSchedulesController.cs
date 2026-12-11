using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class MakeupSchedulesController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;
    private bool IsHr => HttpContext.Session.GetString("role") is "Admin" or "HR";

    public async Task<IActionResult> Index(
        int page = 1,
        string? status = null,
        string? searchTerm = null,
        int? lecturerId = null)
    {
        var qs = new List<string> { $"pageNumber={page}", "pageSize=12" };
        if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
        if (!string.IsNullOrWhiteSpace(searchTerm)) qs.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");
        if (lecturerId.HasValue) qs.Add($"lecturerId={lecturerId.Value}");

        var data = await _api.Get<Paged<MakeupScheduleVm>>("/api/makeup-schedules?" + string.Join("&", qs));
        ViewBag.IsHR = IsHr;
        ViewBag.Status = status;
        ViewBag.SearchTerm = searchTerm;
        ViewBag.LecturerId = lecturerId;
        ViewBag.CurrentUser = HttpContext.Session.GetString("user");
        return View(data);
    }

    [Roles("Admin", "HR")]
    public IActionResult Approvals() => RedirectToAction(nameof(Index), new { status = "Pending" });

    public async Task<IActionResult> Create(int? originalScheduleId = null)
    {
        await LoadLookups();
        return View(new MakeupScheduleFormVm
        {
            OriginalScheduleId = originalScheduleId ?? 0,
            MakeupDate = DateTime.Today.AddDays(1)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MakeupScheduleFormVm vm)
    {
        try
        {
            await _api.Post("/api/makeup-schedules", vm);
            TempData["Ok"] = "Tạo yêu cầu lịch dạy bù thành công (chờ duyệt).";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            ViewBag.Error = ex.Message;
            await LoadLookups();
            return View(vm);
        }
    }

    public async Task<IActionResult> Edit(int id)
    {
        await LoadLookups();
        var item = await _api.Get<MakeupScheduleVm>($"/api/makeup-schedules/{id}");
        return View(new MakeupScheduleFormVm
        {
            Id = item.Id,
            OriginalScheduleId = item.OriginalScheduleId,
            MakeupDate = item.MakeupDate,
            StartPeriod = item.StartPeriod,
            EndPeriod = item.EndPeriod,
            RoomName = item.RoomName,
            Reason = item.Reason
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MakeupScheduleFormVm vm)
    {
        try
        {
            await _api.Put($"/api/makeup-schedules/{id}", vm);
            TempData["Ok"] = "Cập nhật lịch dạy bù thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            ViewBag.Error = ex.Message;
            await LoadLookups();
            return View(vm);
        }
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, string status, string? rejectionReason)
    {
        try
        {
            await _api.Put($"/api/makeup-schedules/{id}/decision", new { status, rejectionReason });
            TempData["Ok"] = status == "Approved" ? "Đã duyệt lịch dạy bù." : "Đã từ chối lịch dạy bù.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await _api.Put($"/api/makeup-schedules/{id}/cancel");
            TempData["Ok"] = "Đã hủy lịch dạy bù.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var item = await _api.Get<MakeupScheduleVm>($"/api/makeup-schedules/{id}");
        var histories = await _api.Get<List<MakeupScheduleHistoryVm>>($"/api/makeup-schedules/{id}/histories");
        ViewBag.Histories = histories;
        ViewBag.IsHR = IsHr;
        return View(item);
    }

    private async Task LoadLookups()
    {
        var schedules = await _api.Get<Paged<TeachingScheduleVm>>("/api/teaching-schedules?status=Approved&pageSize=50");
        var periods = await _api.Get<List<ClassPeriodVm>>("/api/school-calendar/periods");
        ViewBag.OriginalSchedules = schedules.Items.Where(x => !x.HasApprovedMakeup).ToList();
        ViewBag.Periods = periods;
    }
}

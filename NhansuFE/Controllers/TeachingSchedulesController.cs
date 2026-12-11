using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class TeachingSchedulesController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;
    private bool IsHr => HttpContext.Session.GetString("role") is "Admin" or "HR";

    public async Task<IActionResult> Index(
        int page = 1,
        string? viewMode = "month",
        int? lecturerId = null,
        string? className = null,
        string? subjectName = null,
        string? status = null,
        DateTime? fromDate = null,
        DateTime? toDate = null)
    {
        var anchor = fromDate ?? DateTime.Today;
        DateTime computedFrom = anchor.Date;
        DateTime? computedTo = toDate?.Date;

        if (!fromDate.HasValue && !toDate.HasValue)
        {
            if (viewMode == "day")
            {
                computedFrom = DateTime.Today;
                computedTo = DateTime.Today;
            }
            else if (viewMode == "week")
            {
                int diff = (7 + (DateTime.Today.DayOfWeek - DayOfWeek.Monday)) % 7;
                computedFrom = DateTime.Today.AddDays(-diff);
                computedTo = computedFrom.AddDays(6);
            }
            else if (viewMode == "month")
            {
                computedFrom = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                computedTo = computedFrom.AddMonths(1).AddDays(-1);
            }
        }

        var qs = new List<string> { $"pageNumber={page}", "pageSize=12" };
        if (!string.IsNullOrWhiteSpace(viewMode) && viewMode != "all") qs.Add($"viewMode={Uri.EscapeDataString(viewMode)}");
        if (lecturerId.HasValue) qs.Add($"lecturerId={lecturerId.Value}");
        if (!string.IsNullOrWhiteSpace(className)) qs.Add($"className={Uri.EscapeDataString(className)}");
        if (!string.IsNullOrWhiteSpace(subjectName)) qs.Add($"subjectName={Uri.EscapeDataString(subjectName)}");
        if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
        if (viewMode != "all")
        {
            qs.Add($"fromDate={computedFrom:yyyy-MM-dd}");
            if (computedTo.HasValue) qs.Add($"toDate={computedTo.Value:yyyy-MM-dd}");
        }

        var data = await _api.Get<Paged<TeachingScheduleVm>>("/api/teaching-schedules?" + string.Join("&", qs));
        ViewBag.IsHR = IsHr;
        ViewBag.IsAdmin = HttpContext.Session.GetString("role") == "Admin";
        ViewBag.ViewMode = viewMode;
        ViewBag.LecturerId = lecturerId;
        ViewBag.ClassName = className;
        ViewBag.SubjectName = subjectName;
        ViewBag.Status = status;
        ViewBag.FromDate = viewMode == "all" ? null : computedFrom.ToString("yyyy-MM-dd");
        ViewBag.ToDate = viewMode == "all" ? null : computedTo?.ToString("yyyy-MM-dd");

        if (IsHr)
        {
            var lecturers = await _api.Get<Paged<Employee>>("/api/employees?staffGroup=Lecturer&isActive=true&pageSize=50");
            ViewBag.Lecturers = lecturers.Items;
        }

        return View(data);
    }

    [Roles("Admin", "HR")]
    public async Task<IActionResult> Edit(int id = 0)
    {
        await LoadFormLookups();
        if (id == 0)
            return View(new TeachingScheduleFormVm());

        var existing = await _api.Get<TeachingScheduleVm>($"/api/teaching-schedules/{id}");
        return View(new TeachingScheduleFormVm
        {
            Id = existing.Id,
            LecturerId = existing.LecturerId,
            SubjectName = existing.SubjectName,
            ClassName = existing.ClassName,
            TeachingDate = existing.TeachingDate,
            StartPeriod = existing.StartPeriod,
            EndPeriod = existing.EndPeriod,
            RoomName = existing.RoomName,
            Note = existing.Note,
            AutoApprove = existing.Status == "Approved"
        });
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(TeachingScheduleFormVm vm)
    {
        try
        {
            if (vm.Id == 0)
            {
                await _api.Post("/api/teaching-schedules", vm);
                TempData["Ok"] = "Thêm lịch giảng dạy thành công.";
            }
            else
            {
                await _api.Put($"/api/teaching-schedules/{vm.Id}", vm);
                TempData["Ok"] = "Cập nhật lịch giảng dạy thành công.";
            }
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            ViewBag.Error = ex.Message;
            await LoadFormLookups();
            return View("Edit", vm);
        }
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        try
        {
            await _api.Put($"/api/teaching-schedules/{id}/approve");
            TempData["Ok"] = "Đã duyệt lịch giảng dạy.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? note)
    {
        try
        {
            var url = $"/api/teaching-schedules/{id}/cancel" + (string.IsNullOrWhiteSpace(note) ? "" : $"?note={Uri.EscapeDataString(note)}");
            await _api.Put(url);
            TempData["Ok"] = "Đã hủy lịch giảng dạy.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _api.Delete($"/api/teaching-schedules/{id}");
            TempData["Ok"] = "Đã xóa lịch giảng dạy.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadFormLookups()
    {
        var lecturers = await _api.Get<Paged<Employee>>("/api/employees?staffGroup=Lecturer&isActive=true&pageSize=50");
        var periods = await _api.Get<List<ClassPeriodVm>>("/api/school-calendar/periods");
        ViewBag.Lecturers = lecturers.Items;
        ViewBag.Periods = periods;
    }
}

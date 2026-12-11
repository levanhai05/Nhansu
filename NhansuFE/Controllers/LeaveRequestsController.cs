using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class LeaveRequestsController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;
    private bool IsHr => HttpContext.Session.GetString("role") is "Admin" or "HR";

    public async Task<IActionResult> Index(
        int page = 1,
        string? status = null,
        int? leaveTypeId = null,
        int? departmentId = null,
        string? staffGroup = null)
    {
        var qs = new List<string> { $"pageNumber={page}", "pageSize=12" };
        if (!string.IsNullOrWhiteSpace(status)) qs.Add($"status={Uri.EscapeDataString(status)}");
        if (leaveTypeId.HasValue) qs.Add($"leaveTypeId={leaveTypeId.Value}");
        if (departmentId.HasValue) qs.Add($"departmentId={departmentId.Value}");
        if (!string.IsNullOrWhiteSpace(staffGroup)) qs.Add($"staffGroup={Uri.EscapeDataString(staffGroup)}");

        var data = await _api.Get<Paged<LeaveRequestVm>>("/api/leaverequests?" + string.Join("&", qs));
        ViewBag.LeaveTypes = await _api.Get<List<LeaveTypeConfigVm>>("/api/leaverequests/types");
        try { ViewBag.MyBalance = await _api.Get<LeaveBalanceVm>($"/api/leaverequests/balances/me?year={DateTime.Today.Year}"); }
        catch { ViewBag.MyBalance = null; }

        if (IsHr)
            ViewBag.Departments = await _api.Get<List<Department>>("/api/departments");

        ViewBag.IsHR = IsHr;
        ViewBag.Status = status;
        ViewBag.LeaveTypeId = leaveTypeId;
        ViewBag.DepartmentId = departmentId;
        ViewBag.StaffGroup = staffGroup;
        ViewBag.CurrentEmployeeId = HttpContext.Session.GetInt32("employeeId");
        return View(data);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.LeaveTypes = await _api.Get<List<LeaveTypeConfigVm>>("/api/leaverequests/types");
        try { ViewBag.MyBalance = await _api.Get<LeaveBalanceVm>($"/api/leaverequests/balances/me?year={DateTime.Today.Year}"); }
        catch { ViewBag.MyBalance = null; }
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> PreviewDays(DateTime startDate, DateTime endDate)
    {
        try
        {
            var data = await _api.Get<LeavePreviewVm>($"/api/leaverequests/preview-days?startDate={startDate:yyyy-MM-dd}&endDate={endDate:yyyy-MM-dd}");
            return Json(data);
        }
        catch (ApiException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int leaveTypeId, DateTime startDate, DateTime endDate, string reason, IFormFile? evidenceFile)
    {
        try
        {
            int? evidenceFileId = null;
            if (evidenceFile != null && evidenceFile.Length > 0)
            {
                using var ms = new MemoryStream();
                await evidenceFile.CopyToAsync(ms);
                evidenceFileId = await _api.UploadEvidenceFile(ms.ToArray(), evidenceFile.FileName, evidenceFile.ContentType);
            }

            var me = await _api.Get<Employee>("/api/employees/me");
            await _api.Post("/api/leaverequests", new
            {
                employeeId = me.Id,
                leaveTypeId,
                startDate,
                endDate,
                reason,
                evidenceFileId
            });

            TempData["Ok"] = "Gửi đơn nghỉ phép thành công.";
            return RedirectToAction(nameof(Index));
        }
        catch (ApiException ex)
        {
            ViewBag.Error = ex.Message;
            ViewBag.LeaveTypes = await _api.Get<List<LeaveTypeConfigVm>>("/api/leaverequests/types");
            try { ViewBag.MyBalance = await _api.Get<LeaveBalanceVm>($"/api/leaverequests/balances/me?year={DateTime.Today.Year}"); }
            catch { ViewBag.MyBalance = null; }
            return View();
        }
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(int id, string status, string? rejectionReason)
    {
        try
        {
            await _api.Put($"/api/leaverequests/{id}/status", new { status, rejectionReason });
            TempData["Ok"] = status == "Approved" ? "Đã duyệt đơn nghỉ phép." : "Đã từ chối đơn nghỉ phép.";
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
            await _api.Put($"/api/leaverequests/{id}/cancel");
            TempData["Ok"] = "Đã hủy đơn nghỉ phép.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> DownloadEvidence(int fileId)
    {
        var (bytes, contentType, fileName) = await _api.GetFileWithName($"/api/files/{fileId}");
        return File(bytes, contentType, fileName ?? $"minh-chung-{fileId}");
    }

    public async Task<IActionResult> MyBalance(int? year = null)
    {
        int y = year ?? DateTime.Today.Year;
        var balance = await _api.Get<LeaveBalanceVm>($"/api/leaverequests/balances/me?year={y}");
        var histories = await _api.Get<List<LeaveBalanceHistoryVm>>($"/api/leaverequests/balances/histories?year={y}");
        ViewBag.Year = y;
        ViewBag.Histories = histories;
        return View(balance);
    }

    [Roles("Admin", "HR")]
    public async Task<IActionResult> Balances(int? year = null, int? departmentId = null, string? staffGroup = null, string? searchTerm = null)
    {
        int y = year ?? DateTime.Today.Year;
        var qs = new List<string> { $"year={y}" };
        if (departmentId.HasValue) qs.Add($"departmentId={departmentId.Value}");
        if (!string.IsNullOrWhiteSpace(staffGroup)) qs.Add($"staffGroup={Uri.EscapeDataString(staffGroup)}");
        if (!string.IsNullOrWhiteSpace(searchTerm)) qs.Add($"searchTerm={Uri.EscapeDataString(searchTerm)}");

        var list = await _api.Get<List<LeaveBalanceVm>>("/api/leaverequests/balances?" + string.Join("&", qs));
        ViewBag.Departments = await _api.Get<List<Department>>("/api/departments");
        ViewBag.Histories = await _api.Get<List<LeaveBalanceHistoryVm>>($"/api/leaverequests/balances/histories?year={y}");
        ViewBag.Policies = await _api.Get<List<LeavePolicyConfigVm>>("/api/leaverequests/policies");
        ViewBag.Year = y;
        ViewBag.DepartmentId = departmentId;
        ViewBag.StaffGroup = staffGroup;
        ViewBag.SearchTerm = searchTerm;
        return View(list);
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustBalance(int employeeId, int year, decimal daysDelta, string reason)
    {
        try
        {
            await _api.Post("/api/leaverequests/balances/adjust", new { employeeId, year, daysDelta, reason });
            TempData["Ok"] = "Đã điều chỉnh số ngày phép.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Balances), new { year });
    }

    [HttpPost]
    [Roles("Admin", "HR")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> InitializeBalances(int year)
    {
        try
        {
            await _api.Post($"/api/leaverequests/balances/initialize?year={year}", null);
            TempData["Ok"] = $"Đã khởi tạo/đồng bộ hạn mức phép năm {year}.";
        }
        catch (ApiException ex) { TempData["Err"] = ex.Message; }
        return RedirectToAction(nameof(Balances), new { year });
    }
}

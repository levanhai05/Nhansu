using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR", "User")]
public class ReportsController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;
    private bool IsHr => HttpContext.Session.GetString("role") is "Admin" or "HR";

    public async Task<IActionResult> Index(
        int? year = null,
        int? month = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? staffGroup = null)
    {
        int y = year ?? DateTime.Today.Year;
        var qs = BuildQuery(y, month, fromDate, toDate, departmentId, staffGroup);
        var report = await _api.Get<ComprehensiveReportVm>("/api/reports?" + qs);

        ViewBag.IsHR = IsHr;
        ViewBag.Year = y;
        ViewBag.Month = month;
        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.DepartmentId = departmentId;
        ViewBag.StaffGroup = staffGroup;
        ViewBag.Departments = await _api.Get<List<Department>>("/api/departments");
        return View(report);
    }

    [Roles("Admin", "HR")]
    public async Task<IActionResult> ExportExcel(
        int? year = null,
        int? month = null,
        DateTime? fromDate = null,
        DateTime? toDate = null,
        int? departmentId = null,
        string? staffGroup = null)
    {
        int y = year ?? DateTime.Today.Year;
        var qs = BuildQuery(y, month, fromDate, toDate, departmentId, staffGroup);
        var (bytes, contentType, fileName) = await _api.GetFileWithName("/api/reports/export-excel?" + qs);
        return File(bytes, contentType, fileName ?? $"BaoCaoCongPhep_{y}.xlsx");
    }

    private static string BuildQuery(int year, int? month, DateTime? fromDate, DateTime? toDate, int? departmentId, string? staffGroup)
    {
        var qs = new List<string> { $"year={year}" };
        if (month.HasValue) qs.Add($"month={month.Value}");
        if (fromDate.HasValue) qs.Add($"fromDate={fromDate.Value:yyyy-MM-dd}");
        if (toDate.HasValue) qs.Add($"toDate={toDate.Value:yyyy-MM-dd}");
        if (departmentId.HasValue) qs.Add($"departmentId={departmentId.Value}");
        if (!string.IsNullOrWhiteSpace(staffGroup)) qs.Add($"staffGroup={Uri.EscapeDataString(staffGroup)}");
        return string.Join("&", qs);
    }
}

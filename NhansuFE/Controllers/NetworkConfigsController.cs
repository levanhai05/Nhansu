using Microsoft.AspNetCore.Mvc;
using NhansuFE.Models;
using NhansuFE.Services;

namespace NhansuFE.Controllers;

[Roles("Admin", "HR")]
public class NetworkConfigsController(ApiClient api) : Controller
{
    private readonly ApiClient _api = api;

    public async Task<IActionResult> Index()
    {
        try
        {
            var configs = await _api.Get<List<SchoolNetworkConfigVm>>(
                "/api/network-configs?includeInactive=true");

            var status = await _api.Get<NetworkStatusVm>(
                "/api/network-configs/verify-current");

            ViewBag.Status = status;
            ViewBag.IsAdmin = HttpContext.Session.GetString("role") == "Admin";

            return View(configs);
        }
        catch (ApiException ex)
        {
            TempData["Err"] = "Không tải được cấu hình mạng: " + ex.Message;
            return View(new List<SchoolNetworkConfigVm>());
        }
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string name,
        string? ssidDisplay,
        string allowedSubnets,
        string verificationMethod,
        string? networkSecret,
        string? description,
        bool isActive = true)
    {
        try
        {
            await _api.Post("/api/network-configs", new
            {
                name,
                ssidDisplay,
                allowedSubnets,
                verificationMethod,
                networkSecret,
                description,
                isActive
            });

            TempData["Ok"] = "Đã thêm cấu hình mạng trường.";
        }
        catch (ApiException ex)
        {
            TempData["Err"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        string name,
        string? ssidDisplay,
        string allowedSubnets,
        string verificationMethod,
        string? networkSecret,
        string? description,
        bool isActive = true)
    {
        try
        {
            await _api.Put($"/api/network-configs/{id}", new
            {
                name,
                ssidDisplay,
                allowedSubnets,
                verificationMethod,
                networkSecret,
                description,
                isActive
            });

            TempData["Ok"] = "Đã cập nhật cấu hình mạng.";
        }
        catch (ApiException ex)
        {
            TempData["Err"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [Roles("Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, bool isActive)
    {
        try
        {
            await _api.Put(
                $"/api/network-configs/{id}/active?isActive={isActive.ToString().ToLower()}");

            TempData["Ok"] = "Đã cập nhật trạng thái mạng.";
        }
        catch (ApiException ex)
        {
            TempData["Err"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}

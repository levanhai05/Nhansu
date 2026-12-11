using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Net.Http.Headers;
using NhansuFE.Models;
namespace NhansuFE.Services;

public class ApiException(int status, string message) : Exception(message) { public int Status { get; } = status; }

public class ApiClient(HttpClient http, IHttpContextAccessor ctx) {
  static readonly JsonSerializerOptions J = new(JsonSerializerDefaults.Web);
  ISession S => ctx.HttpContext!.Session;

  sealed class UploadResult {
    public int Id { get; set; }
  }

  public Task<int> UploadFile(byte[] bytes, string fileName, string contentType)
    => UploadInternal("/api/files/upload", bytes, fileName, contentType);

  public Task<int> UploadEvidenceFile(byte[] bytes, string fileName, string contentType)
    => UploadInternal("/api/files/upload-evidence", bytes, fileName, contentType);

  async Task<int> UploadInternal(string endpoint, byte[] bytes, string fileName, string contentType) {
    async Task<HttpResponseMessage> Make() {
      var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
      var token = S.GetString("token");

      if (!string.IsNullOrEmpty(token))
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

      AttachClientContextHeaders(request);

      var form = new MultipartFormDataContent();
      var part = new ByteArrayContent(bytes);
      part.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
      form.Add(part, "File", Path.GetFileName(fileName));
      request.Content = form;

      return await Go(request);
    }

    var response = await Make();

    if (response.StatusCode == HttpStatusCode.Unauthorized && await Refresh()) {
      response.Dispose();
      response = await Make();
    }

    if (!response.IsSuccessStatusCode)
      throw new ApiException((int)response.StatusCode, await Err(response));

    var result = await response.Content.ReadFromJsonAsync<UploadResult>(J);
    response.Dispose();
    return result?.Id ?? throw new ApiException(500, "API upload không trả về Id file.");
  }

  public async Task<(byte[] Content, string ContentType, string? FileName)> GetFileWithName(string url) {
    var response = await Send(HttpMethod.Get, url);
    using (response) {
      var bytes = await response.Content.ReadAsByteArrayAsync();
      var type = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
      var name = response.Content.Headers.ContentDisposition?.FileNameStar
        ?? response.Content.Headers.ContentDisposition?.FileName?.Trim('"');
      return (bytes, type, name);
    }
  }

  public async Task<(byte[] Content, string ContentType)> GetFile(string url) {
    var response = await Send(HttpMethod.Get, url);
    using (response) {
      var bytes = await response.Content.ReadAsByteArrayAsync();
      var type = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
      return (bytes, type);
    }
  }

  void AttachClientContextHeaders(HttpRequestMessage r) {
    var httpCtx = ctx.HttpContext;
    if (httpCtx == null) return;

    var clientIp = httpCtx.Connection.RemoteIpAddress?.ToString();
    if (!string.IsNullOrWhiteSpace(clientIp))
      r.Headers.TryAddWithoutValidation("X-Forwarded-For", clientIp);

    var campusToken = httpCtx.Request.Headers["X-Campus-Network-Token"].FirstOrDefault()
      ?? httpCtx.Request.Cookies["CampusNetworkToken"];
    if (!string.IsNullOrWhiteSpace(campusToken))
      r.Headers.TryAddWithoutValidation("X-Campus-Network-Token", campusToken);

    var radiusToken = httpCtx.Request.Headers["X-Radius-Session-Token"].FirstOrDefault()
      ?? httpCtx.Request.Cookies["RadiusSessionToken"];
    if (!string.IsNullOrWhiteSpace(radiusToken))
      r.Headers.TryAddWithoutValidation("X-Radius-Session-Token", radiusToken);
  }

  async Task<HttpResponseMessage> Go(HttpRequestMessage r) {
    try { return await http.SendAsync(r); }
    catch (HttpRequestException ex) { throw new ApiException(0, $"Không kết nối được BE ({http.BaseAddress}): {ex.Message}"); }
  }
  async Task<HttpResponseMessage> Send(HttpMethod m, string url, object? body = null, bool auth = true) {
    HttpRequestMessage Make() {
      var r = new HttpRequestMessage(m, url);
      var t = S.GetString("token");
      if (auth && !string.IsNullOrEmpty(t)) r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", t);
      if (body != null) r.Content = JsonContent.Create(body, body.GetType(), null, J);
      AttachClientContextHeaders(r);
      return r;
    }
    var res = await Go(Make());
    if (res.StatusCode == HttpStatusCode.Unauthorized && auth && await Refresh()) res = await Go(Make());
    if (res.IsSuccessStatusCode) return res;
    throw new ApiException((int)res.StatusCode, await Err(res));
  }
  async Task<bool> Refresh() {
    var rt = S.GetString("refresh");
    if (string.IsNullOrEmpty(rt)) return false;
    var r = await Go(new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh") { Content = JsonContent.Create(new { refreshToken = rt }, null, J) });
    if (!r.IsSuccessStatusCode) return false;
    Store((await r.Content.ReadFromJsonAsync<Tokens>(J))!);
    return true;
  }
  void Store(Tokens t) { S.SetString("token", t.Token); S.SetString("refresh", t.RefreshToken); S.SetString("role", RoleOf(t.Token)); }
  static string RoleOf(string jwt) {
    var p = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
    p = p.PadRight(p.Length + (4 - p.Length % 4) % 4, '=');
    using var d = JsonDocument.Parse(Convert.FromBase64String(p));
    foreach (var c in d.RootElement.EnumerateObject())
      if (c.Name.EndsWith("role", StringComparison.OrdinalIgnoreCase))
        return c.Value.ValueKind == JsonValueKind.Array ? c.Value[0].GetString()! : c.Value.GetString()!;
    return "User";
  }
  static async Task<string> Err(HttpResponseMessage r) {
    var s = await r.Content.ReadAsStringAsync();
    try {
      using var d = JsonDocument.Parse(s); var e = d.RootElement;
      if (e.ValueKind == JsonValueKind.Object) {
        if (e.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String) return m.GetString()!;
        if (e.TryGetProperty("errors", out var er) && er.ValueKind == JsonValueKind.Object)
          return string.Join(" ", er.EnumerateObject().SelectMany(p => p.Value.EnumerateArray().Select(x => x.GetString())));
        if (e.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String) return t.GetString()!;
      }
    } catch { }
    return r.StatusCode == HttpStatusCode.Forbidden ? "Bạn không có quyền thực hiện thao tác này." : $"Lỗi từ BE ({(int)r.StatusCode}).";
  }

  public async Task<T> Get<T>(string url) => (await (await Send(HttpMethod.Get, url)).Content.ReadFromJsonAsync<T>(J))!;
  public async Task<T> PostResult<T>(string url, object? body = null) => (await (await Send(HttpMethod.Post, url, body)).Content.ReadFromJsonAsync<T>(J))!;
  public Task Post(string url, object? body) => Send(HttpMethod.Post, url, body);
  public Task Put(string url, object? body = null) => Send(HttpMethod.Put, url, body);
  public Task Delete(string url) => Send(HttpMethod.Delete, url);
  public async Task Login(string user, string pass) {
    var r = await Send(HttpMethod.Post, "/api/auth/login", new { username = user, password = pass }, false);
    Store((await r.Content.ReadFromJsonAsync<Tokens>(J))!);
    S.SetString("user", user);
    try {
      var me = await Get<Employee>("/api/employees/me");
      S.SetString("staffGroup", me.StaffGroup ?? "SupportStaff");
      S.SetInt32("employeeId", me.Id);
    } catch {
      S.SetString("staffGroup", "");
    }
  }
  public async Task Logout() {
    var rt = S.GetString("refresh");
    try { if (!string.IsNullOrEmpty(rt)) await Send(HttpMethod.Post, "/api/auth/logout", new { refreshToken = rt }, false); } catch { }
    S.Clear();
  }
}

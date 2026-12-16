using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;

namespace ShopAdmin.Services;

public record ApiResult<T>(bool Ok, int Status, T? Data, string? Error);

/// <summary>
/// The only place that talks to the Shop Web API. It adds the logged-in staff member's JWT
/// (kept in the login cookie) to every call and turns error answers into readable text.
/// </summary>
public class ShopApi
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly HttpClient _http;
    private readonly IHttpContextAccessor _ctx;

    public ShopApi(HttpClient http, IHttpContextAccessor ctx) { _http = http; _ctx = ctx; }

    public Task<ApiResult<T>> Get<T>(string path) => Send<T>(HttpMethod.Get, path, null);
    public Task<ApiResult<T>> Post<T>(string path, object? body = null) => Send<T>(HttpMethod.Post, path, body);
    public Task<ApiResult<Models.Unit>> Put(string path, object body) => Send<Models.Unit>(HttpMethod.Put, path, body);
    public Task<ApiResult<Models.Unit>> Delete(string path) => Send<Models.Unit>(HttpMethod.Delete, path, null);

    /// <summary>Uploads one file as multipart form data (form field "file").</summary>
    public Task<ApiResult<T>> PostFile<T>(string path, IFormFile file)
    {
        var content = new MultipartFormDataContent();
        var part = new StreamContent(file.OpenReadStream());
        part.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
        content.Add(part, "file", Path.GetFileName(file.FileName));
        return Send<T>(HttpMethod.Post, path, null, content);
    }

    private async Task<ApiResult<T>> Send<T>(HttpMethod method, string path, object? body, HttpContent? raw = null)
    {
        var http = _ctx.HttpContext!;
        using var req = new HttpRequestMessage(method, path);
        var token = await http.GetTokenAsync("StaffCookie", "access_token");
        if (!string.IsNullOrEmpty(token)) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (raw != null) req.Content = raw;
        else if (body != null) req.Content = JsonContent.Create(body, options: Json);

        HttpResponseMessage res;
        try { res = await _http.SendAsync(req); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return new(false, 0, default, "Cannot reach the Shop API. Is the back end running?");
        }

        using (res)
        {
            if (res.IsSuccessStatusCode)
            {
                if (res.StatusCode == HttpStatusCode.NoContent || res.Content.Headers.ContentLength == 0)
                    return new(true, (int)res.StatusCode, default, null);
                var data = await res.Content.ReadFromJsonAsync<T>(Json);
                return new(true, (int)res.StatusCode, data, null);
            }

            if (res.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrEmpty(token))
                http.Items["ApiUnauthorized"] = true;

            return new(false, (int)res.StatusCode, default, await ReadError(res));
        }
    }

    private static async Task<string> ReadError(HttpResponseMessage res)
    {
        string text = await res.Content.ReadAsStringAsync();
        try
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                if (root.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                {
                    string msg = m.GetString()!;
                    if (root.TryGetProperty("details", out var d) && d.ValueKind == JsonValueKind.Array)
                        msg += " " + string.Join(" ", d.EnumerateArray().Select(x => x.GetString()));
                    return msg;
                }
                if (root.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.Object)
                    return string.Join(" ", e.EnumerateObject()
                        .SelectMany(p => p.Value.EnumerateArray().Select(x => x.GetString())));
            }
        }
        catch (JsonException) {  }

        return res.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has expired. Please log in again.",
            HttpStatusCode.Forbidden => "You are not allowed to do that.",
            HttpStatusCode.NotFound => "Not found.",
            _ => $"The API answered {(int)res.StatusCode} {res.ReasonPhrase}."
        };
    }
}

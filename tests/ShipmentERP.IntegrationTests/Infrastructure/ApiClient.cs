using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using ShipmentERP.Application.Common.Interfaces;

namespace ShipmentERP.IntegrationTests.Infrastructure;

/// <summary>Typed HTTP helper: logs in as a demo user and sends JSON with the API's conventions (camelCase, string enums).</summary>
public sealed class ApiClient
{
    public static readonly JsonSerializerOptions Json = CreateJsonOptions();

    private const string LoginPath = "api/auth/login";
    private const string BearerScheme = "Bearer";

    private readonly HttpClient _http;

    private ApiClient(HttpClient http) => _http = http;

    public static ApiClient Anonymous(WebApplicationFactory<Program> factory) => new(factory.CreateClient());

    public static async Task<ApiClient> LoginAsync(WebApplicationFactory<Program> factory, string email)
    {
        var http = factory.CreateClient();
        var response = await http.PostAsJsonAsync(LoginPath, new { email, password = DemoUsers.Password }, Json);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResult>(Json);
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(BearerScheme, auth!.AccessToken);
        return new ApiClient(http);
    }

    public Task<HttpResponseMessage> GetRawAsync(string path) => _http.GetAsync(path);

    public Task<HttpResponseMessage> PostRawAsync(string path, object? body = null) => _http.PostAsJsonAsync(path, body ?? new { }, Json);

    public async Task<T> GetAsync<T>(string path)
    {
        var response = await _http.GetAsync(path);
        await EnsureSuccessAsync(response, path);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public async Task<T> PostAsync<T>(string path, object? body = null)
    {
        var response = await PostRawAsync(path, body);
        await EnsureSuccessAsync(response, path);
        return (await response.Content.ReadFromJsonAsync<T>(Json))!;
    }

    public async Task PostAsync(string path, object? body = null)
    {
        var response = await PostRawAsync(path, body);
        await EnsureSuccessAsync(response, path);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string path)
    {
        if (response.IsSuccessStatusCode)
            return;
        var problem = await response.Content.ReadAsStringAsync();
        throw new HttpRequestException($"{(int)response.StatusCode} {response.StatusCode} on {path}: {problem}", null, response.StatusCode);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}

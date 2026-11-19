using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using RobRun.Client.Contracts;

namespace RobRun.Client.Infrastructure;

public sealed class ApiClient
{
    public const string BaseUrl = "http://127.0.0.1:5088";
    private readonly HttpClient _http = new() { BaseAddress = new Uri(BaseUrl) };

    public void SetToken(string? token)
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<ApiEnvelope<T>> Send<T>(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        var response = await _http.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
            return new ApiEnvelope<T> { Ok = false, Message = $"Пустой ответ {(int)response.StatusCode}" };
        return JsonSerializer.Deserialize<ApiEnvelope<T>>(text, Json) ?? new ApiEnvelope<T> { Ok = false, Message = "Не разобран ответ" };
    }

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true
    };
}

public sealed class HubLink : IAsyncDisposable
{
    private HubConnection? _connection;

    public async Task Connect(string token, Func<Task> onChanged)
    {
        await DisposeAsync();
        _connection = new HubConnectionBuilder()
            .WithUrl($"{ApiClient.BaseUrl}/hubs/game", o => o.AccessTokenProvider = () => Task.FromResult<string?>(token))
            .WithAutomaticReconnect()
            .Build();
        _connection.On<JsonElement>("stateChanged", async _ => await onChanged());
        await _connection.StartAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is null) return;
        await _connection.DisposeAsync();
        _connection = null;
    }
}

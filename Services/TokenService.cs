using Microsoft.Extensions.Options;
using System.Net;
using System.Text.Json;
using System.Net.Http;
using OrderPoller;


namespace OrderPoller.Services;

public class TokenService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApiOptions _api;
    private readonly PollingOptions _poll;
    private readonly SemaphoreSlim _lock = new(1, 1);

    private string? _accessToken;
    private DateTime _expiresAtUtc = DateTime.MinValue;

    
    private DateTime _windowStartUtc = DateTime.MinValue;
    private int _windowCount = 0;

    public TokenService(IHttpClientFactory httpClientFactory,
                        IOptions<ApiOptions> api,
                        IOptions<PollingOptions> poll)
    {
        _httpClientFactory = httpClientFactory;
        _api = api.Value;
        _poll = poll.Value;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        // TEST MODU
        if (string.IsNullOrWhiteSpace(_api.TokenUrl))
        {
            _accessToken = "DUMMY_LOCAL_TOKEN";
            _expiresAtUtc = DateTime.UtcNow.AddMinutes(10);
            return _accessToken!;
        }
        var skew = TimeSpan.FromSeconds(_poll.RefreshSkewSeconds);
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _expiresAtUtc - skew)
            return _accessToken!;

        await _lock.WaitAsync(ct);
        try
        {
            if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _expiresAtUtc - skew)
                return _accessToken!;

           
            if (DateTime.UtcNow - _windowStartUtc >= TimeSpan.FromHours(1))
            {
                _windowStartUtc = DateTime.UtcNow;
                _windowCount = 0;
            }

            if (_windowCount >= 5)
                throw new InvalidOperationException("Token endpoint saatlik limitine ulaşıldı (5).");

            var client = _httpClientFactory.CreateClient("token");

            var form = new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = _api.ClientId,
                ["client_secret"] = _api.ClientSecret,
                ["scope"] = _api.Scope
            };

            var res = await client.PostAsync(_api.TokenUrl, new FormUrlEncodedContent(form), ct);

            if (res.StatusCode == HttpStatusCode.TooManyRequests)
                throw new InvalidOperationException("Token isteği 429 döndü (rate limit).");

            res.EnsureSuccessStatusCode();

            var json = await res.Content.ReadAsStringAsync(ct);
            var tr = JsonSerializer.Deserialize<TokenResponse>(json,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                     ?? throw new Exception("Token parse edilemedi.");

            _accessToken = tr.access_token;
            _expiresAtUtc = DateTime.UtcNow.AddSeconds(tr.expires_in);
            _windowCount++;

            return _accessToken!;
        }
        finally
        {
            _lock.Release();
        }
    }

    private record TokenResponse(string token_type, int expires_in, string access_token);
}


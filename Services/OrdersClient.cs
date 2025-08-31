using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace OrderPoller.Services;

public class OrdersClient
{
    private readonly IHttpClientFactory _http;
    private readonly TokenService _tokens;
    private readonly ApiOptions _api;

    public OrdersClient(IHttpClientFactory http, TokenService tokens, IOptions<ApiOptions> api)
    {
        _http = http;
        _tokens = tokens;
        _api = api.Value;
    }

    public async Task<string> FetchOrdersJsonAsync(CancellationToken ct)
    {
        
        var token = await _tokens.GetAccessTokenAsync(ct);

        // Orders istemcisi
        var client = _http.CreateClient("orders");
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var res = await client.GetAsync(_api.OrdersUrl, ct);

        
        if ((int)res.StatusCode == 401 || (int)res.StatusCode == 403)
        {
            token = await _tokens.GetAccessTokenAsync(ct);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            res = await client.GetAsync(_api.OrdersUrl, ct);
        }

        res.EnsureSuccessStatusCode();
        return await res.Content.ReadAsStringAsync(ct);
    }
}


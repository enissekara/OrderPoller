using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderPoller.Services;

namespace OrderPoller;

public class OrdersWorker : BackgroundService
{
    private readonly ILogger<OrdersWorker> _log;
    private readonly OrdersClient _client;
    private readonly PollingOptions _opt;

    public OrdersWorker(ILogger<OrdersWorker> log, OrdersClient client, IOptions<PollingOptions> opt)
    {
        _log = log;
        _client = client;
        _opt = opt.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var period = TimeSpan.FromMinutes(_opt.IntervalMinutes);

        
        await DoWork(stoppingToken);

        using var timer = new PeriodicTimer(period);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DoWork(stoppingToken);
        }
    }

    private async Task DoWork(CancellationToken ct)
    {
        try
        {
            var json = await _client.FetchOrdersJsonAsync(ct);
            _log.LogInformation("Sipariþ listesi çekildi. Uzunluk={Len}", json?.Length ?? 0);
            
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "Sipariþ çekme denemesi baþarýsýz.");
        }
    }
}


using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using OrderPoller;
using OrderPoller.Services;

var builder = Host.CreateApplicationBuilder(args);

// appsettings.json -> Options
builder.Services.Configure<ApiOptions>(builder.Configuration.GetSection("Api"));
builder.Services.Configure<PollingOptions>(builder.Configuration.GetSection("Polling"));

// HttpClients
builder.Services.AddHttpClient("token");
builder.Services.AddHttpClient("orders", c =>
{
    c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
});


builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<OrdersClient>();
builder.Services.AddHostedService<OrdersWorker>();

var host = builder.Build();
await host.RunAsync();

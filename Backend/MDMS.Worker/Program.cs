using MDMS.Infrastructure;
using MDMS.Infrastructure.Features.BulkCommands;
using MDMS.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddMdmsPersistence(builder.Configuration);
builder.Services.AddSingleton<MeterCommandQueue>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddHostedService<MeterCommandWorker>();
await builder.Build().RunAsync();

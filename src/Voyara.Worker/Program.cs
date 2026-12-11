using Voyara.Application.DependencyInjection;
using Voyara.Infrastructure.DependencyInjection;
using Voyara.Infrastructure.Configuration;
using Voyara.Worker;

var builder = Host.CreateApplicationBuilder(args);

ProductionConfigurationValidator.Validate(builder.Configuration, builder.Environment);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<GuideRequestExpirationWorker>();

var host = builder.Build();
await host.RunAsync();

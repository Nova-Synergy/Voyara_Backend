using Voyara.Application.DependencyInjection;
using Voyara.Infrastructure.DependencyInjection;
using Voyara.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<GuideRequestExpirationWorker>();

var host = builder.Build();
host.Run();

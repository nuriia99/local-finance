using LocalFinance.Application.Impl;
using LocalFinance.Infrastructure.Impl;
using LocalFinance.Presentation.WebApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPresentation();

var app = builder.Build();

app.MapPresentation();

await app.RunAsync();

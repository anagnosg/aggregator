using WeatherAggregator.Api.Configuration;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();
builder.Services.AddCore();
builder.Services.AddWeatherProviders(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();

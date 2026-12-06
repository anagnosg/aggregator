using WeatherAggregator.Api.Configuration;
using WeatherAggregator.Api.ErrorHandling;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();
builder.Services.AddCore(builder.Configuration);
builder.Services.AddWeatherProviders(builder.Configuration);

var app = builder.Build();

app.StartRequestStatistics();

// GlobalExceptionHandler handles every exception; the empty fallback only satisfies the middleware's setup check.
app.UseExceptionHandler(_ => { });
app.UseStatusCodePages(StatusCodeErrors.WriteAsync);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();

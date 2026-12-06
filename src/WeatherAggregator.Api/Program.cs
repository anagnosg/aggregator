using WeatherAggregator.Api.Authentication;
using WeatherAggregator.Api.Configuration;
using WeatherAggregator.Api.ErrorHandling;
using WeatherAggregator.Core.Configuration;
using WeatherAggregator.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();
builder.Services.AddApiAuthentication(builder.Configuration);
builder.Services.AddCore(builder.Configuration);
builder.Services.AddWeatherProviders(builder.Configuration);

var app = builder.Build();

app.StartRequestStatistics();

// GlobalExceptionHandler handles every exception; the empty fallback only satisfies the middleware's setup check.
app.UseExceptionHandler(_ => { });
app.UseStatusCodePages(StatusCodeErrors.WriteAsync);

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    // The document describes how to get in, so it is readable without a token.
    app.MapOpenApi().AllowAnonymous();
}

app.MapControllers();

app.Run();

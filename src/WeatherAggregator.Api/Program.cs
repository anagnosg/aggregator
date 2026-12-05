using WeatherAggregator.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddControllers();
builder.Services.AddWeatherServices(builder.Configuration);

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapControllers();

app.Run();
public partial class Program;

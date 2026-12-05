using WeatherAggregator.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new UtcDateTimeOffsetJsonConverter()));
builder.Services.AddWeatherServices(builder.Configuration);

var app = builder.Build();
if (app.Environment.IsDevelopment()) app.MapOpenApi();

app.MapControllers();

app.Run();
public partial class Program;

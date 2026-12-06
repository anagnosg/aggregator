using System.ComponentModel.DataAnnotations;
using WeatherAggregator.Auth;

var builder = WebApplication.CreateBuilder(args);

// IdentityServer needs the settings while it is registered, so they are read and checked here.
var options = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
Validator.ValidateObject(options, new ValidationContext(options), validateAllProperties: true);

// Signing keys (RS256) are created and rotated by IdentityServer and kept in the keys folder.
builder.Services
    .AddIdentityServer()
    .AddInMemoryApiScopes(IdentityServerConfig.ApiScopes(options))
    .AddInMemoryApiResources(IdentityServerConfig.ApiResources(options))
    .AddInMemoryClients(IdentityServerConfig.Clients(options));

var app = builder.Build();

app.UseIdentityServer();

app.Run();

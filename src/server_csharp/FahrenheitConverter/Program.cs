using System.Text.Json;
using FahrenheitConverter;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi;

var port = int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var parsedPort)
    ? parsedPort
    : 3000;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls($"http://localhost:{port}");
var oauthAuthority = builder.Configuration["OAuth2:Authority"]
    ?? throw new InvalidOperationException("OAuth2:Authority must be configured.");
var oauthAudience = builder.Configuration["OAuth2:Audience"]
    ?? throw new InvalidOperationException("OAuth2:Audience must be configured.");

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});
builder.Services.AddSingleton<TemperatureConverter>();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = oauthAuthority;
        options.Audience = oauthAudience;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    });
builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Temperatuur Converter Service",
        Version = "1.0.0",
        Description = "Web service for temperature conversions between Kelvin, Celsius, and Fahrenheit."
    });
    options.AddSecurityDefinition("OAuth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = JwtBearerDefaults.AuthenticationScheme,
        BearerFormat = "JWT",
        Description = "OAuth 2.0 access token issued by the configured authority."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("OAuth2", document)] = []
    });
    options.OperationFilter<ConvertEndpointOperationFilter>();
});

var app = builder.Build();

app.Use(async (context, next) =>
{
    if (context.Request.Path == "/api-docs")
    {
        context.Response.Redirect("/api-docs/", permanent: true);
        return;
    }

    if (context.Request.Path == "/openapi.json")
    {
        context.Request.Path = "/openapi/v1.json";
    }

    await next();
});

app.UseSwagger(options =>
{
    options.RouteTemplate = "openapi/{documentName}.json";
});
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api-docs";
    options.SwaggerEndpoint("/openapi.json", "Temperatuur Converter Service v1");
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

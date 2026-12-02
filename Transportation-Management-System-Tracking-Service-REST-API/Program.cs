using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Transportation_Management_System_Tracking_Service_REST_API.Data;
using Transportation_Management_System_Tracking_Service_REST_API.Data.Interfaces;
using Transportation_Management_System_Tracking_Service_REST_API.Data.Repositories;
using Transportation_Management_System_Tracking_Service_REST_API.Middlewares;
using Transportation_Management_System_Tracking_Service_REST_API.Middlewares.Interfaces;
using Transportation_Management_System_Tracking_Service_REST_API.SignalRControllers;
using Transportation_Management_Systems_Portal_Tracking_Service_REST_API.Middlewares;

var builder = WebApplication.CreateBuilder(args);

// Keycloak / JWT authentication
var keycloakSection = builder.Configuration.GetSection("Keycloak");
var authority = keycloakSection.GetValue<string>("Authority");
var clientId = keycloakSection.GetValue<string>("ClientId");
var requireHttps = keycloakSection.GetValue<bool?>("RequireHttpsMetadata") ?? true;

// Add services to the container.
// --------- Database ------------
builder.Services.AddDbContext<TMSDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("TMS-Database")
    )
);

// --------- Rabbit MQ Messaging Queue Middleware ------------
builder.Services.AddSingleton<IRabbitMQConnection, RabbitMQConnectionMiddleware>();

// --------- Interface contract & actual repository ----------
builder.Services.AddScoped<ITrackingEventRepo, TrackingRepo>();
builder.Services.AddScoped<IMQProducer, MqProducer>();

builder.Services.AddControllers();
builder.Services.AddSignalR(options =>
{
    options.EnableDetailedErrors = true;
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        options.RequireHttpsMetadata = requireHttps;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = true,
            ValidIssuers = new[]
            {
                "http://localhost:8080/realms/transportation-management-system",
                "http://10.0.2"
            },
            RoleClaimType = ClaimTypes.Role
        };

        // Read JWT from query string for SignalR WebSocket handshakes
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/tracking"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    })
    .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>("BasicAuth", null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("BasicAuthOnly", policy =>
    {
        policy.AddAuthenticationSchemes("BasicAuth");
        policy.RequireAuthenticatedUser();
    });

    options.AddPolicy("ShipperOrBasicAuth", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, "BasicAuth");
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context => context.User?.Identity!.AuthenticationType == "BasicAuth" || context.User!.IsInRole("shipper"));
    });

    options.AddPolicy("ReceiverOrBasicAuth", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, "BasicAuth");
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context => context.User?.Identity!.AuthenticationType == "BasicAuth" || context.User!.IsInRole("receiver"));
    });

    options.AddPolicy("ShipperOrReceiverOrBasicAuth", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, "BasicAuth");
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context =>
        context.User?.Identity!.AuthenticationType == "BasicAuth" || context.User!.IsInRole("receiver") || context.User!.IsInRole("shipper"));
    });

    options.AddPolicy("ShipperOrReceiverOrDriverOrBasicAuth", policy =>
    {
        policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme, "BasicAuth");
        policy.RequireAuthenticatedUser();
        policy.RequireAssertion(context =>
        context.User?.Identity!.AuthenticationType == "BasicAuth" || context.User!.IsInRole("receiver") || context.User!.IsInRole("shipper") || context.User!.IsInRole("driver"));
    });
});

builder.Services.AddAuthorization();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.MapHub<TrackingHubController>("/hubs/tracking");

app.Run();

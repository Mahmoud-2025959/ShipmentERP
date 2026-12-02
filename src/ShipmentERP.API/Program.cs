using System.Text.Json.Serialization;
using Serilog;
using ShipmentERP.API.Infrastructure;
using ShipmentERP.API.Middleware;
using ShipmentERP.Application;
using ShipmentERP.Application.Common.Interfaces;
using ShipmentERP.Infrastructure;
using ShipmentERP.Infrastructure.Persistence.Seed;
using ShipmentERP.API.Controllers;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddPermissionAuthorization();

builder.Services.AddProblemDetails();
builder.Services.AddProblemDetailsMappers();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithJwt();
builder.Services.AddFrontendCors(builder.Configuration);
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    // Applies migrations and seeds demo data (company, departments, users per role, customers, vendors, drivers, policies).
    await app.Services.InitialiseDatabaseAsync();
}

app.UseHttpsRedirection();
app.UseCors(CorsSettings.FrontendPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks(ApiRoutes.Health).AllowAnonymous();

app.Run();

/// <summary>Exposed for WebApplicationFactory in integration tests.</summary>
public partial class Program { }

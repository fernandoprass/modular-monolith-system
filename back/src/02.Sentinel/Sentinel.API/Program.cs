using Shared.Infrastructure;
using Sentinel.API.Configure;
using Sentinel.API.Middlewares;
using Sentinel.Domain;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
   options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
}); 

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSharedExceptionHandling(SentinelConst.System.ModuleName);
builder.Services.AddScoped<IExceptionSystemLogPublisher, SentinelExceptionSystemLogPublisher>();
builder.Services.AddSentinelModule(builder.Configuration);
builder.Services.AddSharedAuthorization();
builder.Services.AddRemotePermissionEvaluator(builder.Configuration);
builder.Services.AddSharedApiVersioning();
builder.Services.AddSharedAuthentication(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
   app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("api/v{version:apiVersion}/sentinel/health", () => Results.Ok(new { Status = "Ok", Module = SentinelConst.System.ModuleName }));

app.Run();

public partial class Program { }

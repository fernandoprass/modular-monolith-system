using Shared.Infrastructure;
using Courier.API.Configure;
using Courier.Domain;
using Courier.Infrastructure;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;
using StackExchange.Redis;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
   options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSharedExceptionHandling(CourierConst.System.ModuleName);
builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddCourierModule(builder.Configuration);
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

app.MapGet("api/v{version:apiVersion}/courier/health", async (
   CourierDbContext courierDbContext,
   IConnectionMultiplexer redis,
   CancellationToken cancellationToken) =>
{
   await courierDbContext.PingAsync(cancellationToken);
   await redis.GetDatabase().PingAsync();

   return Results.Ok(new { Status = "Ok", Module = CourierConst.System.ModuleName });
});

app.Run();

public partial class Program { }

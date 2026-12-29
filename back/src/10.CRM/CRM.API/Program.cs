using CRM.API.Configure;
using CRM.Domain;
using Shared.Domain;
using Shared.Infrastructure;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSharedExceptionHandling(CrmConst.System.ModuleName);
builder.Services.AddSharedInfrastructure(builder.Configuration,
   builder.Configuration.GetConnectionString(SharedConst.Database.ConnectionString) ?? string.Empty);
builder.Services.AddRemotePermissionEvaluator(builder.Configuration);
builder.Services.AddCrmModule(builder.Configuration);
builder.Services.AddSharedApiVersioning();
builder.Services.AddSharedAuthentication(builder.Configuration, useRawClaims: true);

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

app.MapGet("api/v{version:apiVersion}/crm/health", () => Results.Ok(new { Status = "Ok", Module = CrmConst.System.ModuleName }));

app.Run();

public partial class Program { }

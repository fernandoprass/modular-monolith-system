using Shared.Infrastructure;
using Shared.Domain;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSharedExceptionHandling(SharedConst.System.ModuleName);
builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddRemotePermissionEvaluator(builder.Configuration);
builder.Services.AddSharedApiVersioning(readVersionHeader: false);
builder.Services.AddSharedAuthentication(builder.Configuration);
var app = builder.Build();
app.UseExceptionHandler();
if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

public partial class Program { }

using IAM.API.Configure;
using IAM.Domain;
using Shared.Infrastructure;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers().AddJsonOptions(options =>
{
   options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
}); 

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSharedExceptionHandling(IamConst.System.ModuleName);
builder.Services.AddSharedInfrastructure(builder.Configuration,
   builder.Configuration.GetConnectionString(IamConst.Database.ConnectionString));
builder.Services.AddIamModule(builder.Configuration);

builder.Services.AddSharedApiVersioning();
builder.Services.AddSharedAuthentication(builder.Configuration, useRawClaims: true);

var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("api/v{version:apiVersion}/iam/health", () => Results.Ok(new { Status = "Ok", Module = IamConst.System.ModuleName }));

app.Run();

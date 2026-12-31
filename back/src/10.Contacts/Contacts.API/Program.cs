using Contacts.API.Configure;
using Contacts.Domain;
using Shared.Domain;
using Shared.Infrastructure;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddSharedExceptionHandling(ContactsConst.System.ModuleName);
builder.Services.AddSharedInfrastructure(builder.Configuration,
   builder.Configuration.GetConnectionString(SharedConst.Database.ConnectionString) ?? string.Empty);
builder.Services.AddRemotePermissionEvaluator(builder.Configuration);
builder.Services.AddContactsModule(builder.Configuration);
DependencyInjection.Configure(builder);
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

app.MapGet("api/v{version:apiVersion}/contacts/health", () => Results.Ok(new { Status = "Ok", Module = ContactsConst.System.ModuleName }));

app.Run();

public partial class Program { }

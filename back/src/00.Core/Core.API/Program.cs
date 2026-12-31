using Core.API;
using Courier.API.Configure;
using Courier.API.Controllers;
using IAM.API.Configure;
using IAM.API.Controllers;
using Sentinel.API.Configure;
using Sentinel.API.Controllers;
using Shared.Infrastructure;
using Shared.Infrastructure.Configurations;
using Shared.Infrastructure.ExceptionHandling;
using Shared.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);
const string FrontendCorsPolicy = "FrontendCorsPolicy";

builder.Services
   .AddControllers()
   .AddApplicationPart(typeof(UserController).Assembly)
   .AddApplicationPart(typeof(LogController).Assembly)
   .AddApplicationPart(typeof(EmailController).Assembly)
   .AddApplicationPart(typeof(Contacts.API.Configure.ContactsModule).Assembly)
   .AddApplicationPart(typeof(Shared.API.Controllers.LookupController).Assembly);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSharedExceptionHandling(CoreConst.ModuleName);
builder.Services.AddCors(options =>
{
   options.AddPolicy(FrontendCorsPolicy, policy =>
   {
      var allowedOrigins = builder.Configuration
         .GetSection("Cors:AllowedOrigins")
         .Get<string[]>() ?? [];

      policy
         .WithOrigins(allowedOrigins)
         .AllowAnyHeader()
         .AllowAnyMethod();
   });
});

builder.Services.AddSharedInfrastructure(builder.Configuration);
builder.Services.AddIamModule(builder.Configuration);
builder.Services.AddSentinelModule(builder.Configuration);
builder.Services.AddCourierModule(builder.Configuration);

Contacts.API.Configure.ContactsModule.AddContactsModule(builder.Services, builder.Configuration);
Contacts.API.Configure.DependencyInjection.Configure(builder);

builder.Services.AddSharedApiVersioning();
builder.Services.AddSharedAuthentication(builder.Configuration, useRawClaims: true);

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
   app.UseSwagger();
   app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(FrontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }

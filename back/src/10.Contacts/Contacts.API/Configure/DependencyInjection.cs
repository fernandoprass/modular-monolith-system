using Contacts.Application.Contracts;
using Contacts.Application.Services;
using Contacts.Application.Validators;
using Contacts.Domain.QueryRepositories;
using Contacts.Domain.Repositories;
using Contacts.Infrastructure.QueryRepositories;
using Contacts.Infrastructure.Repositories;
using Shared.Application.Contracts;
using Shared.Infrastructure.Security;

namespace Contacts.API.Configure;

public class DependencyInjection
{
   public static void Configure(WebApplicationBuilder builder)
   {
      RegisterOrchestrators(builder);
      RegisterServices(builder);
      RegisterRepositories(builder);
      RegisterValidators(builder);
      RegisterUserContext(builder);
   }

   private static void RegisterOrchestrators(WebApplicationBuilder builder)
   {
      //null
   }

   private static void RegisterRepositories(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IPersonRepository, PersonRepository>();
      builder.Services.AddScoped<IPersonQueryRepository, PersonQueryRepository>();
   }

   private static void RegisterServices(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IPersonService, PersonService>();
   }

   private static void RegisterValidators(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IPersonValidator, PersonValidator>();
   }

   private static void RegisterUserContext(WebApplicationBuilder builder)
   {
      builder.Services.AddHttpContextAccessor();
      builder.Services.AddScoped<IUserContext, AspNetUserContext>();
   }
}

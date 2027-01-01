using Contacts.Application.Contracts;
using Contacts.Application.Orchestrators;
using Contacts.Application.Services;
using Contacts.Application.Validators;
using Contacts.Domain.QueryRepositories;
using Contacts.Domain.Repositories;
using Contacts.Infrastructure.QueryRepositories;
using Contacts.Infrastructure.Repositories;

namespace Contacts.API.Configure;

public class DependencyInjection
{
   public static void Configure(WebApplicationBuilder builder)
   {
      RegisterOrchestrators(builder);
      RegisterServices(builder);
      RegisterRepositories(builder);
      RegisterValidators(builder);
   }

   private static void RegisterOrchestrators(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IPersonOrchestrator, PersonOrchestrator>();
   }

   private static void RegisterRepositories(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IAddressRepository, AddressRepository>();
      builder.Services.AddScoped<IAddressQueryRepository, AddressQueryRepository>();
      builder.Services.AddScoped<IPersonRepository, PersonRepository>();
      builder.Services.AddScoped<IPersonQueryRepository, PersonQueryRepository>();
   }

   private static void RegisterServices(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IAddressService, AddressService>();
      builder.Services.AddScoped<IPersonService, PersonService>();
   }

   private static void RegisterValidators(WebApplicationBuilder builder)
   {
      builder.Services.AddScoped<IAddressValidator, AddressValidator>();
      builder.Services.AddScoped<IPersonValidator, PersonValidator>();
   }
}

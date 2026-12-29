using Contacts.Domain;
using Contacts.Domain.Interfaces;
using Contacts.Infrastructure.UoW;
using Shared.Domain;
using Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Contacts.Infrastructure;

public static class ContactsDependencyInjection
{
   public static IServiceCollection AddContactsInfrastructure(this IServiceCollection services, IConfiguration configuration)
   {
      var connection = configuration.GetConnectionString(ContactsConst.Database.ConnectionString)
         ?? configuration.GetConnectionString(SharedConst.Database.ConnectionString)
         ?? throw new InvalidOperationException("Contacts database connection string is required.");
      services.AddDbContext<ContactsDbContext>(options => options.ConfigureApiDatabase(connection));
      services.AddScoped<IContactsUnitOfWork, ContactsUnitOfWork>();
      return services;
   }
}

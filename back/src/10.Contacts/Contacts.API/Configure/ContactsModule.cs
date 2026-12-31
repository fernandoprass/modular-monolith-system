using Contacts.Infrastructure;

namespace Contacts.API.Configure;

public static class ContactsModule
{
   public static IServiceCollection AddContactsModule(this IServiceCollection services, IConfiguration configuration) =>
      services.AddContactsInfrastructure(configuration);
}

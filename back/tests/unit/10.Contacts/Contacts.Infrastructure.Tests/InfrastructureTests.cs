using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Contacts.Infrastructure.Tests;

public class RegistrationTests
{
   [Fact]
   public void RegistrationWorksWithoutRunningDatabases()
   {
      var services = new ServiceCollection();
      IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
         new Dictionary<string, string?> { ["ConnectionStrings:ContactsDb"] = "Host=localhost;Database=contacts_test" }).Build();
      services.AddSingleton(configuration);
      services.AddContactsInfrastructure(configuration);

      using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
      using var scope = provider.CreateScope();
      scope.ServiceProvider.GetRequiredService<ContactsDbContext>().Model.GetDefaultSchema().Should().Be("contacts");
   }
}

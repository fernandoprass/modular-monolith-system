using Microsoft.EntityFrameworkCore;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CRM.Infrastructure.Tests;

public class RegistrationTests
{
   [Fact]
   public void RegistrationWorksWithoutRunningDatabases()
   {
      var services = new ServiceCollection();
      IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(
         new Dictionary<string, string?> { ["ConnectionStrings:CrmDb"] = "Host=localhost;Database=crm_test" }).Build();
      services.AddSingleton(configuration);
      services.AddCrmInfrastructure(configuration);

      using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
      using var scope = provider.CreateScope();
      scope.ServiceProvider.GetRequiredService<CrmDbContext>().Model.GetDefaultSchema().Should().Be("crm");
   }
}

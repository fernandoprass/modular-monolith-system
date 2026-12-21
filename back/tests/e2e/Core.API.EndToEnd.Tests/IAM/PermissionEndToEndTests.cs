using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using IAM.Domain.DTOs.Requests;

namespace Core.API.EndToEnd.Tests.Iam;

[Collection<IamCollection>]
public class PermissionEndToEndTests(IamFixture fixture)
{
   // Scenario: Find a known permission using search filters
   // Given the shared organization with a logged-in administrator
   // When the administrator searches active permissions for IAM users
   // And filters by the read action
   // Then the results contain the iam.users.read permission
   [Fact]
   public async Task PermissionFlow_ShouldSearchPermissionsAndFindKnownPermission()
   {
      var (_, adminApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);

      var permissions = await adminApi.SearchPermissionsAsync(
         new PermissionSearchRequest(null, "iam", "users", IamPermission.Users.Read.Split('.')[2], null, false),
         TestContext.Current.CancellationToken);

      Assert.Contains(permissions, permission => permission.Code == IamPermission.Users.Read);
   }
}

using Core.API.EndToEnd.Tests.Iam;
using Core.API.EndToEnd.Tests.Infrastructure;
using IAM.Domain;
using Shared.Domain.DTOs.Requests;

namespace Core.API.EndToEnd.Tests.Parameters;

[Collection<IamCollection>]
public class ParameterEndToEndTests(IamFixture fixture)
{
   private const string OverrideValue = "30";
   private const string DefaultValue = "90";

   // Scenario: Override a parameter and restore its default value
   // Given the shared organization with a logged-in administrator
   // And the maximum password age parameter has a default value of 90 days
   // When the administrator finds the parameter and overrides it with 30 days
   // Then reading its value returns 30 days with an override flag and identifier
   // And a cached read preserves the override metadata while another tenant sees the default
   // When the administrator deletes that override
   // Then reading its value returns 90 days with no override flag or identifier
   [Fact]
   public async Task ParameterFlow_ShouldOverrideReadDeleteOverrideAndReadDefaultValue()
   {
      var (_, authenticatedApi) = await fixture.GetPrimaryAsync(TestContext.Current.CancellationToken);

      var parameters = await authenticatedApi.SearchParametersAsync(
         new ParameterSearchRequest(null, null, null, IamParam.Security.MaxPasswordAgeInDays, null),
         TestContext.Current.CancellationToken);
      var parameter = parameters.Single(parameter => parameter.Key == IamParam.Security.MaxPasswordAgeInDays);

      await authenticatedApi.SaveParameterOverrideAsync(
         parameter.Id,
         new ParameterOwnerUpdateRequest(OverrideValue),
         TestContext.Current.CancellationToken);
      var overriddenValue = await authenticatedApi.GetParameterValueAsync(
         IamParam.Security.MaxPasswordAgeInDays,
         TestContext.Current.CancellationToken);

      Assert.NotNull(overriddenValue.ParameterOverrideId);

      var ct = TestContext.Current.CancellationToken;
      try
      {
         var cached = await authenticatedApi.GetParameterValueAsync(parameter.Key, ct);
         var (_, other) = await fixture.GetSecondaryAsync(ct);
         var foreign = await other.GetParameterValueAsync(parameter.Key, ct);
         Assert.Equal(DefaultValue, foreign.Value);
         Assert.False(foreign.IsOverride);
         Assert.Null(foreign.ParameterOverrideId);
         Assert.Equal(OverrideValue, cached.Value);
         Assert.True(cached.IsOverride);
         Assert.Equal(overriddenValue.ParameterOverrideId, cached.ParameterOverrideId);
         Assert.Equal(parameter.Id, cached.Id);
         Assert.Equal(DefaultValue, cached.DefaultValue);
         Assert.Equal(overriddenValue.OverrideType, cached.OverrideType);
         Assert.Equal(overriddenValue.Type, cached.Type);
         Assert.True(cached.CanBeOverride);
      }
      finally
      {
         await authenticatedApi.DeleteParameterOverrideAsync(overriddenValue.ParameterOverrideId.Value, CancellationToken.None);
      }
      var defaultValue = await authenticatedApi.GetParameterValueAsync(
         IamParam.Security.MaxPasswordAgeInDays,
         TestContext.Current.CancellationToken);

      Assert.Equal(OverrideValue, overriddenValue.Value);
      Assert.True(overriddenValue.IsOverride);
      Assert.Equal(DefaultValue, defaultValue.Value);
      Assert.False(defaultValue.IsOverride);
      Assert.Null(defaultValue.ParameterOverrideId);
   }
}

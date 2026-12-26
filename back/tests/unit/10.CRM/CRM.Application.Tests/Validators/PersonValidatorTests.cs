using FluentAssertions;
using CRM.Application.Validators;
using CRM.Domain.DTOs.Requests;

namespace CRM.Application.Tests.Validators;

public sealed class PersonValidatorTests
{
   private readonly PersonValidator _validator = new();

   [Theory]
   [InlineData(true, true)]
   [InlineData(false, false)]
   public void ValidateCreate_ChecksOrganizationId(bool hasOrganizationId, bool expectedSuccess)
   {
      var orgId = hasOrganizationId ? Guid.NewGuid() : Guid.Empty;
      var request = new PersonCreateRequest(orgId);

      var result = _validator.ValidateCreate(request);

      result.IsSuccess.Should().Be(expectedSuccess);
   }

   [Fact]
   public void ValidateUpdate_WhenEntityIsNull_Fails()
   {
      var result = _validator.ValidateUpdate(null, new PersonUpdateRequest());

      result.IsSuccess.Should().BeFalse();
   }
}

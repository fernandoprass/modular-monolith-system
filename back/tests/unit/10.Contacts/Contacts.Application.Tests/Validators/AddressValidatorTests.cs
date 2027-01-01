using FluentAssertions;
using Contacts.Application.Validators;
using Contacts.Domain.DTOs.Requests;

namespace Contacts.Application.Tests.Validators;

public sealed class AddressValidatorTests
{
   private readonly AddressValidator _validator = new();

   [Theory]
   [InlineData(true, true)]
   [InlineData(false, false)]
   public void ValidateCreate_ChecksOrganizationId(bool hasOrganizationId, bool expectedSuccess)
   {
      var orgId = hasOrganizationId ? Guid.NewGuid() : Guid.Empty;
      var request = new AddressCreateRequest();

      var result = _validator.ValidateCreate(request, orgId);

      result.IsSuccess.Should().Be(expectedSuccess);
   }

   [Fact]
   public void ValidateUpdate_WhenEntityIsNull_Fails()
   {
      var result = _validator.ValidateUpdate(null, new AddressUpdateRequest());

      result.IsSuccess.Should().BeFalse();
   }
}

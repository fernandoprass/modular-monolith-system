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
   public void ValidateInput_RequiresCityId(bool hasCityId, bool expectedSuccess)
   {
      var cityId = hasCityId ? Guid.NewGuid() : Guid.Empty;
      var request = new AddressInputDto("Main", "1", "", "D01", "", Guid.NewGuid(), Guid.NewGuid(), cityId);

      var result = _validator.ValidateInput(request);

      result.IsSuccess.Should().Be(expectedSuccess);
   }
}

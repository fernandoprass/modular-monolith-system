using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Myce.FluentValidator;
using Myce.Response;
using Shared.Domain.Messages;

namespace Contacts.Application.Validators;

public sealed class AddressValidator : IAddressValidator
{
   public Result ValidateInput(AddressInputDto? input)
   {
      if (input is null)
      {
         return Result.Failure(new NotFoundError(ContactsConst.Entity.Address));
      }

      var validator = new FluentValidator<AddressInputDto>()
         .RuleFor(x => x.Street).IsRequired().MaxLength(200)
         .RuleFor(x => x.Number).IsRequired().MaxLength(20)
         .RuleFor(x => x.Complement).MaxLength(200)
         .RuleFor(x => x.PostalCode).IsRequired().MaxLength(20)
         .RuleFor(x => x.CountryLkpId).IsNotEqualTo(Guid.Empty)
         .RuleFor(x => x.CountrySubdivisionLkpId).IsNotEqualTo(Guid.Empty)
         .RuleFor(x => x.CityLkpId).IsNotEqualTo(Guid.Empty);

      return validator.Validate(input) ? Result.Success() : Result.Failure(validator.Messages);
   }
}

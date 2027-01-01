using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Myce.FluentValidator;
using Myce.Response;
using Shared.Domain.Messages;

namespace Contacts.Application.Validators;

public sealed class AddressValidator : IAddressValidator
{
   public Result ValidateCreate(AddressCreateRequest request, Guid organizationId)
   {
      var validator = new FluentValidator<AddressCreateRequest>()
         .RuleForValue(organizationId).IsRequired().IsNotEqualTo(Guid.Empty);

      return validator.Validate(request)
         ? Result.Success()
         : Result.Failure(validator.Messages);
   }

   public Result ValidateUpdate(Address? entity, AddressUpdateRequest request)
   {
      var validator = new FluentValidator<AddressUpdateRequest>()
         .RuleForValue(entity).IsNotNull(new NotFoundError(ContactsConst.Entity.Address));

      return validator.Validate(request)
         ? Result.Success()
         : Result.Failure(validator.Messages);
   }
}

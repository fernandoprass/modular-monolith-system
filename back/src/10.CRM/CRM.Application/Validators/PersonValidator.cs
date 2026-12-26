using CRM.Application.Contracts;
using CRM.Domain;
using CRM.Domain.DTOs.Requests;
using CRM.Domain.Entities;
using Myce.FluentValidator;
using Myce.Response;
using Shared.Domain.Messages;

namespace CRM.Application.Validators;

public sealed class PersonValidator : IPersonValidator
{
   public Result ValidateCreate(PersonCreateRequest request)
   {
      var validator = new FluentValidator<PersonCreateRequest>()
         .RuleFor(x => x.Type).IsRequired()
         .RuleFor(x => x.DocumentType).IsRequired()
         .RuleFor(x => x.DocumentNumber).IsRequired()
         .RuleFor(x => x.Name).IsRequired().MinLength(3);

      return validator.Validate(request)
         ? Result.Success()
         : Result.Failure(validator.Messages);
   }

   public Result ValidateUpdate(Person? entity, PersonUpdateRequest request)
   {
      var validator = new FluentValidator<PersonUpdateRequest>()
         .RuleFor(x => x.Type).IsRequired()
         .RuleFor(x => x.DocumentType).IsRequired()
         .RuleFor(x => x.DocumentNumber).IsRequired()
         .RuleFor(x => x.Name).IsRequired().MinLength(3)
         .RuleForValue(entity).IsNotNull(new NotFoundError(CrmConst.Entity.Person));

      return validator.Validate(request)
         ? Result.Success()
         : Result.Failure(validator.Messages);
   }
}

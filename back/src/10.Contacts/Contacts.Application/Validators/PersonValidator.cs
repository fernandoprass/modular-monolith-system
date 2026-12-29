using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Contacts.Domain.Enums;
using IAM.Domain.Messages;
using Myce.FluentValidator;
using Myce.Response;
using Shared.Domain.Messages;

namespace Contacts.Application.Validators;

internal sealed record CommonEditField(
   PersonType Type,
   string Name,
   Guid DocumentTypeId,
   string DocumentNumber,
   string Phone,
   string Email,
   Guid CountryLkpId
);

internal static class PersonRequestMapper
{
   public static CommonEditField ToCommonEditField(
       this PersonCreateRequest request) =>
       new(
           request.Type,
           request.Name,
           request.DocumentTypeId,
           request.DocumentNumber,
           request.Phone,
           request.Email,
           request.CountryLkpId
       );

   public static CommonEditField ToCommonEditField(
       this PersonUpdateRequest request) =>
       new(
           request.Type,
           request.Name,
           request.DocumentTypeId,
           request.DocumentNumber,
           request.Phone,
           request.Email,
           request.CountryLkpId
       );
}

public sealed class PersonValidator : IPersonValidator
{
   private static RuleBuilder<CommonEditField, bool> ValidatorForCommonFields(CommonEditField commonFields, bool isDocumentNumberUsed)
   {
      return new FluentValidator<CommonEditField>()
         .RuleFor(x => x.Type).IsRequired().IsInEnum()
         .RuleFor(x => x.DocumentTypeId).IsRequired().IsNotEqualTo(Guid.Empty)
         .RuleFor(x => x.DocumentNumber).IsRequired()
         .RuleFor(x => x.Name).IsRequired().MinLength(3)
         .RuleFor(x => x.Email).If(x => !string.IsNullOrWhiteSpace(x.Email), rb => rb.IsValidEmailAddress()) 
         .RuleForValue(isDocumentNumberUsed).IsFalse(new DocumentNumberAlreadyExistsError(commonFields.DocumentNumber));
   }

   public Result ValidateCreate(PersonCreateRequest request, bool isDocumentNumberUsed)
   {
      var commonFields = request.ToCommonEditField();

      var validator = ValidatorForCommonFields(commonFields, isDocumentNumberUsed);

      return validator.Validate(commonFields)
         ? Result.Success()
         : Result.Failure(validator.Messages);
   }

   public Result ValidateUpdate(Person? entity, PersonUpdateRequest request, bool isDocumentNumberUsed)
   {
      var commonFields = request.ToCommonEditField();

      var validatorCommonFields = ValidatorForCommonFields(commonFields, isDocumentNumberUsed);

      var validatorUpdateUniqueFields = new FluentValidator<PersonUpdateRequest>()
         .RuleForValue(entity).IsNotNull(new NotFoundError(ContactsConst.Entity.Person));

      var resultCommonFields = validatorCommonFields.Validate(commonFields)
         ? Result.Success()
         : Result.Failure(validatorCommonFields.Messages);

      var resultUpdateUniqueFields = validatorUpdateUniqueFields.Validate(request)
         ? Result.Success()
         : Result.Failure(validatorUpdateUniqueFields.Messages);

      var result = Result.Merge(resultCommonFields, resultUpdateUniqueFields);

      return result;
   }
}

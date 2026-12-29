using Contacts.Application.Validators;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Contacts.Domain.Enums;
using FluentAssertions;

namespace Contacts.Application.Tests.Validators;

public sealed class PersonValidatorTests
{
   private readonly PersonValidator _validator = new();

   [Fact]
   public void ValidateCreate_HappyPath_ReturnsSuccess()
   {
      var request = CreateValidRequest();

      var result = _validator.ValidateCreate(request, isDocumentNumberUsed: false);

      result.IsSuccess.Should().BeTrue();
   }

   [Fact]
   public void ValidateCreate_AllConditionsFail_ReturnsFailureWithAllErrors()
   {
      var request = new PersonCreateRequest
      (
         PersonType.Company, 
         "Al",    
         Guid.Empty,  //DocumentTypeId
         "ABC123",//DocumentNumber 
         "123456789", //Phone
         "test@example",
         Guid.NewGuid() //CountryLkpId
      );

      var result = _validator.ValidateCreate(request, isDocumentNumberUsed: true);

      result.IsSuccess.Should().BeFalse();
      // Verify all 4 rules failed (DocumentTypeId, DocumentNumber, Name, Email, isDocumentNumberUsed)
      result.Messages.Should().HaveCount(4);
   }

   [Fact]
   public void ValidateUpdate_HappyPath_ReturnsSuccess()
   {
      // Arrange
      var entity = Person.Create(
         PersonType.Company,
         "Jane Doe",
         Guid.NewGuid(),
         "DOC-12345",
         "+3531234567",
         "jane.doe@example.com",
         Guid.NewGuid(),
         Guid.NewGuid()
      );

      var request = CreateValidUpdateRequest();

      var result = _validator.ValidateUpdate(entity, request, isDocumentNumberUsed: false);

      result.IsSuccess.Should().BeTrue();
   }

   [Fact]
   public void ValidateUpdate_AllConditionsFail_ReturnsFailureWithEntityAndCommonErrors()
   {
      Person? entity = null; // Fails IsNotNull(NotFoundError)
      var request = new PersonUpdateRequest(
         PersonType.Individual, 
         "AB",            
         Guid.Empty, 
         string.Empty, 
         "123456789",
         "test@example",
         Guid.NewGuid()
      );

      var result = _validator.ValidateUpdate(entity, request, isDocumentNumberUsed: true);

      result.IsSuccess.Should().BeFalse();
      // Includes NotFoundError + all common field validation errors
      result.Messages.Should().HaveCountGreaterThanOrEqualTo(5);
   }

   private static PersonCreateRequest CreateValidRequest() => new(
      PersonType.Individual, 
      "Jane Doe",
      Guid.NewGuid(),
      "DOC-12345",
      "+3531234567",
      "jane.doe@example.com",
      Guid.NewGuid()
   );

   private static PersonUpdateRequest CreateValidUpdateRequest() => new(
      PersonType.Company,
      "Jane Doe",
      Guid.NewGuid(),
      "DOC-12345",
      "+3531234567",
      "jane.doe@example.com",
      Guid.NewGuid()
   );
}


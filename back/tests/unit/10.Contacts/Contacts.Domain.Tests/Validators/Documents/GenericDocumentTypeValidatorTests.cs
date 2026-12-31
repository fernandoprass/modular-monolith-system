using Contacts.Domain.Enums;
using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class GenericDocumentTypeValidatorTests
{
   [Theory]
   [InlineData(DocumentType.Passport, "AB12345", true)]
   [InlineData(DocumentType.Passport, "ab12345", true)]
   [InlineData(DocumentType.Passport, "ab1234z", true)]
   [InlineData(DocumentType.Passport, "123", false)]          // Shorter than 5 chars
   [InlineData(DocumentType.Passport, "INVALID_ID!", false)]  // Contains invalid characters
   [InlineData(DocumentType.Other, "ANY-DOC-123", true)]      // No regex defined, non-empty is accepted
   [InlineData(DocumentType.NationalId, "999888", true)]      // No regex defined, non-empty is accepted
   [InlineData(DocumentType.Other, "", false)]
   [InlineData(DocumentType.Other, "   ", false)]
   [InlineData(DocumentType.Passport, null, false)]
   public void IsValid_ShouldValidateAgainstDefinitionRegex(DocumentType type, string? value, bool expected)
   {
      var result = GenericDocumentTypeValidator.IsValid(type, value);

      result.Should().Be(expected);
   }
}

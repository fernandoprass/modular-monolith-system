using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class PortugalDocumentTypeValidatorTests
{
   [Theory]
   [InlineData("501442600", true)]
   [InlineData("501 442 600", true)]
   [InlineData("123 456 789", false)]
   [InlineData("123.456.789", false)]
   [InlineData("123456789", false)]  // Valid mod-11 check digit (9), but doesn't exist
   [InlineData("123456780", false)]  // Invalid check digit
   [InlineData("000000000", false)]
   [InlineData("450000000", false)]
   [InlineData("501442601", false)]
   [InlineData("12345", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsNif_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = PortugalDocumentTypeValidator.IsNif(value);

      result.Should().Be(expected);
   }
}

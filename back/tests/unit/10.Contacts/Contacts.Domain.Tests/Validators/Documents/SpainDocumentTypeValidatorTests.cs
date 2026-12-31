using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class SpainDocumentTypeValidatorTests
{
   [Theory]
   [InlineData("12345678Z", true)]
   [InlineData("12345678-z", true)]
   [InlineData("00000000T", true)]
   [InlineData("12345678A", false)] // Invalid check letter
   [InlineData("1234567Z", false)]  // Too short
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsDni_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = SpainDocumentTypeValidator.IsDni(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("X1234567L", true)]
   [InlineData("Y1234567X", true)]
   [InlineData("Z1234567R", true)]
   [InlineData("x-1234567-l", true)]
   [InlineData("X1234567A", false)] // Invalid check letter
   [InlineData("A1234567L", false)] // Invalid prefix
   [InlineData("X123456L", false)]  // Too short
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsNie_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = SpainDocumentTypeValidator.IsNie(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("A58818501", true)]
   [InlineData("B12345674", true)]
   [InlineData("Q2818001F", true)]
   [InlineData("A58818502", false)] // Invalid control digit
   [InlineData("A5881850A", false)] // Prefix A requires a numeric control character
   [InlineData("Q28180014", false)] // Prefix Q requires a letter control character
   [InlineData("I12345674", false)] // Invalid prefix
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsCif_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = SpainDocumentTypeValidator.IsCif(value);

      result.Should().Be(expected);
   }
}

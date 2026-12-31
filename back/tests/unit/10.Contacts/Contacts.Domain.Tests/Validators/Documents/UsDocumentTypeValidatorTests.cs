using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class UsDocumentTypeValidatorTests
{
   [Theory]
   [InlineData("123456789", true)]
   [InlineData("123-45-6789", true)]
   [InlineData("000-45-6789", false)]
   [InlineData("666-45-6789", false)]
   [InlineData("900-45-6789", false)]
   [InlineData("123-00-6789", false)]
   [InlineData("123-45-0000", false)]
   [InlineData("12345", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsSsn_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = UsDocumentTypeValidator.IsSsn(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("123456789", true)]
   [InlineData("12-3456789", true)]
   [InlineData("000000000", false)]
   [InlineData("00-0000000", false)]
   [InlineData("12345", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsEin_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = UsDocumentTypeValidator.IsEin(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("912-70-1234", true)]
   [InlineData("950-69-1234", false)]
   [InlineData("950-93-1234", false)]
   [InlineData("912-94-1234", true)]
   [InlineData("950-70-1234", true)]
   [InlineData("950701234", true)]
   [InlineData("999-88-9999", true)]
   [InlineData("850-70-1234", false)] // don't start with 9
   [InlineData("000000000", false)]
   [InlineData("950-70-12", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsItin_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = UsDocumentTypeValidator.IsItin(value);

      result.Should().Be(expected);
   }
}

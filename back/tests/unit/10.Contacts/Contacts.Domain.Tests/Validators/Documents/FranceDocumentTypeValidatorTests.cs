using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class FranceDocumentTypeValidatorTests
{
   [Theory]
   [InlineData("100000000000047", true)]
   [InlineData("1 00 00 00 000 000 47", true)]
   [InlineData("200000000000094", true)]
   [InlineData("100000000000048", false)] // Invalid check key
   [InlineData("300000000000047", false)] // Invalid first digit
   [InlineData("10000000000004", false)]  // Too short
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsNir_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = FranceDocumentTypeValidator.IsNir(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("000000000", false)]
   [InlineData("732829320", true)]
   [InlineData("732 829 320", true)]
   [InlineData("732829321", false)] // Fails Luhn check
   [InlineData("73282932", false)]  // Too short
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsSiren_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = FranceDocumentTypeValidator.IsSiren(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("00000000000000", false)]
   [InlineData("73282932000074", true)]
   [InlineData("732 829 320 00074", true)]
   [InlineData("73282932000075", false)] // Fails Luhn check
   [InlineData("7328293200007", false)]  // Too short
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsSiret_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = FranceDocumentTypeValidator.IsSiret(value);

      result.Should().Be(expected);
   }
}

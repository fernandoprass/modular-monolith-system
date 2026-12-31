using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class BrazilDocumentTypeValidatorTests
{
   [Theory]
   [InlineData("52998224725", true)]
   [InlineData("529.982.247-25", true)]
   [InlineData("00000000000", false)]
   [InlineData("111.111.111-11", false)]
   [InlineData("52998224726", false)]
   [InlineData("123", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsCpf_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = BrazilDocumentTypeValidator.IsCpf(value);

      result.Should().Be(expected);
   }

   [Theory]
   [InlineData("00.000.000/E08G-12", true)]
   [InlineData("00000000e08g12", true)]
   [InlineData("00000000E08G13", false)]
   [InlineData("00000000E08G1A", false)]
   [InlineData("11222333000181", true)]
   [InlineData("11.222.333/0001-81", true)]
   [InlineData("00000000000000", false)]
   [InlineData("11.111.111/1111-11", false)]
   [InlineData("11222333000182", false)]
   [InlineData("12345", false)]
   [InlineData("", false)]
   [InlineData(null, false)]
   public void IsCnpj_ShouldValidateExpectedResult(string? value, bool expected)
   {
      var result = BrazilDocumentTypeValidator.IsCnpj(value);

      result.Should().Be(expected);
   }
}

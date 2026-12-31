using Contacts.Domain.Catalogs;
using Contacts.Domain.Enums;
using Contacts.Domain.Validators.Documents;
using FluentAssertions;

namespace Contacts.Domain.Tests.Validators.Documents;

public sealed class DocumentTypeValidatorTests
{
   [Theory]
   [InlineData(DocumentType.Other, "abc", "")]
   [InlineData(DocumentType.Passport, "AB12345", "AB")]
   [InlineData(DocumentType.NationalId, "abc", "")]
   [InlineData(DocumentType.DriverLicense, "abc", "")]
   [InlineData(DocumentType.TaxId, "abc", "")]
   [InlineData(DocumentType.SocialSecurity, "abc", "")]
   [InlineData(DocumentType.ResidencePermit, "abc", "")]
   [InlineData(DocumentType.BrazilCpf, "52998224725", "52998224726")]
   [InlineData(DocumentType.BrazilCnpj, "00000000E08G12", "11222333000182")]
   [InlineData(DocumentType.BrazilRg, "AB123", "AB")]
   [InlineData(DocumentType.PortugalNif, "501442600", "501442601")]
   [InlineData(DocumentType.UsSsn, "123456789", "666456789")]
   [InlineData(DocumentType.UsEin, "123456789", "000000000")]
   [InlineData(DocumentType.UsItin, "912701234", "950691234")]
   [InlineData(DocumentType.SpainDni, "12345678Z", "12345678A")]
   [InlineData(DocumentType.SpainNie, "X1234567L", "X1234567A")]
   [InlineData(DocumentType.SpainCif, "A58818501", "A58818502")]
   [InlineData(DocumentType.FranceNir, "180012A00100161", "180012A00100162")]
   [InlineData(DocumentType.FranceNir, "180012B00100188", "180012B00100189")]
   [InlineData(DocumentType.FranceSiren, "732829320", "732829321")]
   [InlineData(DocumentType.FranceSiret, "73282932000074", "73282932000075")]
   public void IsValidNumber_AppliesTheRulesForEachType(DocumentType type, string valid, string invalid)
   {
      DocumentTypeValidator.IsValidNumber(type, valid).Should().BeTrue();
      DocumentTypeValidator.IsValidNumber(type, invalid).Should().BeFalse();
      DocumentTypeValidator.IsValidNumber(type, null).Should().BeFalse();

      var definition = DocumentTypeCatalog.All.Single(d => d.Type == type);
      if (definition.InputRegex is not null)
         valid.Should().MatchRegex(definition.InputRegex);
   }

   [Theory]
   [InlineData(DocumentType.BrazilCpf, true, false)]
   [InlineData(DocumentType.BrazilCnpj, false, true)]
   [InlineData(DocumentType.PortugalNif, true, true)]
   [InlineData((DocumentType)255, false, false)]
   public void IsValidForPersonType_ChecksEligibility(DocumentType type, bool individual, bool company)
   {
      DocumentTypeValidator.IsValidForPersonType(type, PersonType.Individual).Should().Be(individual);
      DocumentTypeValidator.IsValidForPersonType(type, PersonType.Company).Should().Be(company);
      DocumentTypeValidator.IsValidForPersonType(type, (PersonType)255).Should().BeFalse();
   }

   [Fact]
   public void IsValidNumber_RejectsUnknownType() =>
      DocumentTypeValidator.IsValidNumber((DocumentType)255, "12345").Should().BeFalse();
}

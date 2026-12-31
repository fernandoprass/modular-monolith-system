using Contacts.Domain.Enums;
using Contacts.Domain.Catalogs;
using FluentAssertions;
using System.Text.RegularExpressions;

namespace Contacts.Domain.Tests.Catalogs;

public sealed class DocumentTypeCatalogTests
{
   [Fact]
   public void TryGet_OnlyCreatesTheRequestedDefinitionUntilAllIsRead()
   {
      var created = new List<DocumentType>();
      var cache = new DocumentTypeCatalog.Cache(type =>
      {
         created.Add(type);
         return DocumentTypeCatalog.Create(type);
      });

      cache.TryGet((DocumentType)255, out _).Should().BeFalse();
      created.Should().BeEmpty();

      cache.TryGet(DocumentType.BrazilCpf, out var cpf).Should().BeTrue();
      cache.TryGet(DocumentType.BrazilCpf, out var repeated).Should().BeTrue();
      repeated.Should().BeSameAs(cpf);
      created.Should().Equal(DocumentType.BrazilCpf);

      var all = cache.All;
      all.Should().ContainSingle(d => d.Type == DocumentType.BrazilCpf).Which.Should().BeSameAs(cpf);
      cache.All.Should().BeSameAs(all);
      all.Select(d => d.Type).Should().Equal(Enum.GetValues<DocumentType>());
      created.Order().Should().Equal(Enum.GetValues<DocumentType>());
   }

   [Fact]
   public void All_ShouldContainEveryDocumentTypeEnumValue()
   {
      var enumValues = Enum.GetValues<DocumentType>();
      var definitions = DocumentTypeCatalog.All;

      var definedTypes = definitions.Select(d => d.Type).ToArray();

      definedTypes.Should().BeEquivalentTo(enumValues,
          because: "every DocumentType enum value must have a definition in All");
   }

   [Fact]
   public void TryGet_ReturnsTheCatalogEntryForEveryType()
   {
      foreach (var entry in DocumentTypeCatalog.All)
      {
         DocumentTypeCatalog.TryGet(entry.Type, out var found).Should().BeTrue();
         found.Should().BeSameAs(entry);
      }
   }

   [Fact]
   public void All_ShouldNotHaveDuplicateTypesOrCodes()
   {
      var definitions = DocumentTypeCatalog.All;

      definitions.Select(d => d.Type)
          .Should().OnlyHaveUniqueItems();

      definitions.Select(d => (d.CountryCode, d.Code))
          .Should().OnlyHaveUniqueItems();
   }

   [Fact]
   public void All_ShouldHaveValidMetadataForEveryDefinition()
   {
      var definitions = DocumentTypeCatalog.All;

      foreach (var def in definitions)
      {
         def.Code.Should().MatchRegex("^[a-z0-9-]+$");
         def.Name.Should().NotBeNullOrWhiteSpace();
         def.IsActive.Should().BeTrue();
         (def.IsForIndividuals || def.IsForCompanies).Should().BeTrue(
             because: $"{def.Type} must apply to individuals, companies, or both");

         if (def.InputRegex is not null)
         {
            var action = () => _ = new Regex(def.InputRegex, RegexOptions.Compiled);
            action.Should().NotThrow(because: $"invalid regex in {def.Type}: {def.InputRegex}");
         }
      }
   }

   [Fact]
   public void All_CountrySpecificDefinitions_ShouldHaveValidCountryCodeAndParentType()
   {
      string[] validCountries = ["BRA", "PRT", "USA", "ESP", "FRA"];

      var definitions = DocumentTypeCatalog.All;

      foreach (var def in definitions.Where(d => d.CountryCode is not null))
      {
         validCountries.Should().Contain(def.CountryCode!);
         def.ParentType.Should().NotBeNull(
             because: $"country-specific document {def.Type} should declare a ParentType");
      }
   }

   [Theory]
   [InlineData(DocumentType.BrazilCpf, "cpf", "BRA", DocumentType.TaxId, true, false)]
   [InlineData(DocumentType.BrazilCnpj, "cnpj", "BRA", DocumentType.TaxId, false, true)]
   [InlineData(DocumentType.BrazilRg, "rg", "BRA", DocumentType.NationalId, true, false)]
   [InlineData(DocumentType.PortugalNif, "nif", "PRT", DocumentType.TaxId, true, true)]
   [InlineData(DocumentType.UsSsn, "ssn", "USA", DocumentType.TaxId, true, false)]
   [InlineData(DocumentType.UsEin, "ein", "USA", DocumentType.TaxId, false, true)]
   [InlineData(DocumentType.FranceNir, "nir", "FRA", DocumentType.SocialSecurity, true, false)]
   public void TryGet_ShouldMapExpectedProperties(
       DocumentType type,
       string expectedCode,
       string expectedCountry,
       DocumentType expectedParent,
       bool expectedIndividual,
       bool expectedCompany)
   {
      DocumentTypeCatalog.TryGet(type, out var def).Should().BeTrue();
      def.Should().NotBeNull();

      def.Code.Should().Be(expectedCode);
      def.CountryCode.Should().Be(expectedCountry);
      def.ParentType.Should().Be(expectedParent);
      def.IsForIndividuals.Should().Be(expectedIndividual);
      def.IsForCompanies.Should().Be(expectedCompany);
   }

   [Fact]
   public void TryGet_UnknownType_ReturnsFalse()
   {
      DocumentTypeCatalog.TryGet((DocumentType)255, out var definition).Should().BeFalse();
      definition.Should().BeNull();
   }
}

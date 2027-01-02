using FluentAssertions;
using Shared.Domain.Catalogs;
using Shared.Domain.Enums;
using Shared.Domain.ValueObjects;

namespace Shared.Domain.Tests.Catalogs;

public class LookupTypeCatalogTests
{
   [Fact]
   public void DefaultCatalogResolvesNormalizedNamesAndProtectsCountryData()
   {
      var catalog = LookupTypeCatalog.Default;
      catalog.Find(" Country ").Should().BeEquivalentTo(
         new LookupTypeDefinition("country", null, false, LookupCodeFormat.Text, 3, SortedBy: LookupSortBy.Value));
      catalog.Find("country-subdivision").Should().BeEquivalentTo(
         new LookupTypeDefinition("country-subdivision", "country", true, LookupCodeFormat.Text, 2, SortedBy: LookupSortBy.Value));
      catalog.Find("unknown").Should().BeNull();
      catalog.All.Should().BeInAscendingOrder(x => x.Type, StringComparer.Ordinal);
   }

   [Theory]
   [InlineData("missing")]
   [InlineData("child")]
   public void RejectsUnknownParentsAndCycles(string parent)
   {
      var create = () => new LookupTypeCatalog([
         new("root", parent, false, LookupCodeFormat.Text, 3),
         new("child", "root", false, LookupCodeFormat.Text, 2)
      ]);
      create.Should().Throw<InvalidOperationException>();
   }

   [Fact]
   public void RejectsZeroPaddingForTextCodes()
   {
      var create = () => new LookupTypeCatalog([new("test", null, true, LookupCodeFormat.Text, 3, 3, true)]);
      create.Should().Throw<InvalidOperationException>();
   }
}

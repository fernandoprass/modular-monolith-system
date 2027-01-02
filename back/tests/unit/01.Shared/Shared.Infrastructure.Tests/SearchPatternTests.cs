using FluentAssertions;
using Shared.Infrastructure.QueryRepositories;

namespace Shared.Infrastructure.Tests;

public class SearchPatternTests
{
   [Theory]
   [InlineData("Porto", "Porto")]
   [InlineData("50%", @"50\%")]
   [InlineData("A_B", @"A\_B")]
   [InlineData(@"A\B", @"A\\B")]
   [InlineData(@"\%_", @"\\\%\_")]
   public void OnlyTheRequestedWildcardsAreAdded(string value, string escaped)
   {
      SearchPattern.Contains(value).Should().Be("%" + escaped + "%");
      SearchPattern.StartsWith(value).Should().Be(escaped + "%");
      SearchPattern.EndsWith(value).Should().Be("%" + escaped);
   }
}

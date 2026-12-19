using System.Text.Json;
using FluentAssertions;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.Entities;

namespace Shared.Domain.Tests;

public class LookupTests
{
   [Fact]
   public void UnrelatedUpdatesPreserveMetadataExactlyAndExplicitClearRemovesIt()
   {
      using var metadata = JsonDocument.Parse("{\"number\":9007199254740993}");
      LookupTranslationRequest[] translations = [new("en-US", "ABC", "Value", null, true)];
      var lookup = Lookup.Create(new("test", null, null, true, translations, metadata));
      var revision = lookup.Revision;
      lookup.Update(new(null, false, translations));
      lookup.Metadata!.RootElement.GetProperty("number").GetInt64().Should().Be(9007199254740993L);
      lookup.Revision.Should().Be(revision + 1);
      lookup.Update(new(null, false, translations, UpdateMetadata: true));
      lookup.Metadata.Should().BeNull();
   }
}

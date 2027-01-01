using Shared.Domain.Catalogs;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Infrastructure.QueryRepositories;

namespace Shared.Infrastructure.Tests;

public class LookupItemsQueryTests
{
   [Fact]
   public async Task ExistsAsyncAcceptsOnlyActiveGlobalAndOwnOrganizationLookups()
   {
      await using var db = new ItemsDbContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var organizationId = Guid.NewGuid();
      var token = TestContext.Current.CancellationToken;
      Lookup Item(string code, Guid? owner, bool active) => Lookup.Create(new("country", null, owner, active,
         [new("en-US", code, code, null, true)]));
      var globalItem = Item("AA", null, true);
      var own = Item("BB", organizationId, true);
      var foreign = Item("CC", Guid.NewGuid(), true);
      var inactiveGlobal = Item("DD", null, false);
      var inactiveOwn = Item("EE", organizationId, false);
      db.Lookups.AddRange(globalItem, own, foreign, inactiveGlobal, inactiveOwn);
      await db.SaveChangesAsync(token);
      var repository = new LookupQueryRepository(db, LookupTypeCatalog.Default);

      var validIds = new List<Guid>();
      foreach (var id in new[] { globalItem.Id, own.Id, foreign.Id, inactiveGlobal.Id, inactiveOwn.Id, Guid.NewGuid() })
      {
         if (await repository.ExistsAsync(id, organizationId, token))
            validIds.Add(id);
      }

      validIds.Should().BeEquivalentTo(new[] { globalItem.Id, own.Id });
   }

   [Fact]
   public async Task ItemsRespectScopeParentSortingFallbackAndSelectedItem()
   {
      await using var db = new ItemsDbContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var tenant = Guid.NewGuid();
      var parent = Guid.NewGuid();
      Lookup Item(string code, string value, Guid? owner = null, Guid? parentId = null, bool active = true,
         string type = "country-subdivision") => Lookup.Create(new(type, parentId ?? parent, owner, active,
            [new("en-US", code, value, null, true)]));
      var first = Item("ZZ", "Alpha", tenant);
      var second = Item("AA", "Beta");
      var selected = Item("CC", "Inactive selection", active: false);
      var foreign = Item("DD", "Foreign", Guid.NewGuid());
      var otherParent = Item("EE", "Other parent", parentId: Guid.NewGuid());
      var otherType = Item("FF", "Other type", type: "country");
      db.Lookups.AddRange(first, second, selected, foreign, otherParent, otherType);
      await db.SaveChangesAsync(TestContext.Current.CancellationToken);
      var repository = new LookupQueryRepository(db, LookupTypeCatalog.Default);
      var request = new LookupItemsRequest("country-subdivision", ParentId: parent,
         LanguageCode: "pt-BR", SelectedId: selected.Id, Take: 1);

      var items = await repository.GetItemsAsync(request, tenant, LookupSortBy.Value, TestContext.Current.CancellationToken);

      items.Select(x => x.Id).Should().Equal(first.Id, selected.Id);
      items[0].Value.Should().Be("Alpha");
      items[1].IsActive.Should().BeFalse();
      foreach (var excluded in new[] { foreign, otherParent, otherType })
      {
         var scoped = await repository.GetItemsAsync(request with { SelectedId = excluded.Id }, tenant,
            LookupSortBy.Code, TestContext.Current.CancellationToken);
         scoped.Select(x => x.Id).Should().Equal(second.Id);
      }

      var deduplicated = await repository.GetItemsAsync(request with { SelectedId = first.Id }, tenant,
         LookupSortBy.Value, TestContext.Current.CancellationToken);
      deduplicated.Should().ContainSingle();
   }

   [Fact]
   public async Task ManagementOrdersEachTypeBeforePaging()
   {
      await using var db = new ItemsDbContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var catalog = new LookupTypeCatalog([
         new("a", null, true, LookupCodeFormat.Text, 2),
         new("b", null, true, LookupCodeFormat.Text, 2, SortedBy: LookupSortBy.Value)
      ]);
      Lookup Item(string type, string code, string value) =>
         Lookup.Create(new(type, null, null, true, [new("en-US", code, value, null, true)]));
      db.Lookups.AddRange(Item("b", "AA", "Zulu"), Item("b", "ZZ", "Alpha"),
         Item("a", "ZZ", "Alpha"), Item("a", "AA", "Zulu"));
      var token = TestContext.Current.CancellationToken;
      await db.SaveChangesAsync(token);

      var page = await new LookupQueryRepository(db, catalog).GetAsync(
         new(LanguageCode: "en-US", PageSize: 3), null, token);

      page.Items.Select(x => (x.Type, x.Code)).Should().Equal(("a", "AA"), ("a", "ZZ"), ("b", "ZZ"));
   }

   [Theory]
   [InlineData("en-US", false, false, true, "Porto", "pt-BR")]
   [InlineData("en-US", false, true, true, "Oporto", "es-ES")]
   [InlineData("es-ES", true, false, true, "English name", "en-US")]
   [InlineData("pt-BR", true, true, true, "Porto", "pt-BR")]
   [InlineData("en-US", false, false, false, "OPO", null)]
   public async Task LocalizedReadsChooseTheSameActiveTranslation(string language, bool english, bool spanish,
      bool portuguese, string expected, string? expectedLanguage)
   {
      await using var db = new ItemsDbContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var city = Lookup.Create(new("city", null, null, true, [
         new("pt-BR", "OPO", "Porto", null, portuguese),
         new("es-ES", "OPO", "Oporto", null, spanish),
         new("en-US", "OPO", "English name", null, english)
      ]));
      var token = TestContext.Current.CancellationToken;
      db.Lookups.Add(city);
      await db.SaveChangesAsync(token);
      var repository = new LookupQueryRepository(db, LookupTypeCatalog.Default);

      var page = await repository.GetAsync(new(LanguageCode: language), null, token);
      var items = await repository.GetItemsAsync(new("city", LanguageCode: language), null, LookupSortBy.Value, token);
      var parent = await repository.GetParentAsync(city.Id, language, null, token);

      page.Items.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Value = expected, LanguageCode = expectedLanguage });
      items.Should().ContainSingle().Which.Value.Should().Be(expected);
      parent!.Value.Should().Be(expected);
   }

   [Fact]
   public async Task SelectorCodePagePreservesScopeAndIncludesSavedInactiveSelection()
   {
      await using var db = new ItemsDbContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var tenant = Guid.NewGuid();
      var parent = Guid.NewGuid();
      Lookup Item(string code, Guid? owner, bool active = true) => Lookup.Create(
         new("city", parent, owner, active, [new("pt-BR", code, "Porto", null, true)]));
      var foreign = Item("AA", Guid.NewGuid());
      var saved = Item("BB", tenant, false);
      var first = Item("CC", null);
      var next = Item("DD", tenant);
      var token = TestContext.Current.CancellationToken;
      db.Lookups.AddRange(next, first, saved, foreign);
      await db.SaveChangesAsync(token);
      var repository = new LookupQueryRepository(db, LookupTypeCatalog.Default);
      var request = new LookupItemsRequest("city", ParentId: parent, LanguageCode: "en-US", Take: 1, SelectedId: saved.Id);

      var items = await repository.GetItemsAsync(request, tenant, LookupSortBy.Code, token);

      items.Select(x => x.Id).Should().Equal(first.Id, saved.Id);
      items.Should().OnlyContain(x => x.Value == "Porto");
   }

   private sealed class ItemsDbContext(DbContextOptions<SharedDbContext> options) : SharedDbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         // This test checks query behavior, not PostgreSQL mappings.
         modelBuilder.Ignore<Parameter>();
         modelBuilder.Ignore<ParameterOverride>();
         modelBuilder.Entity<Lookup>().Ignore(x => x.Metadata);
         modelBuilder.Entity<Lookup>().HasMany(x => x.Translations).WithOne().HasForeignKey(x => x.LookupId);
         modelBuilder.Entity<Lookup>().HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId);
      }

      protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) { }
   }
}

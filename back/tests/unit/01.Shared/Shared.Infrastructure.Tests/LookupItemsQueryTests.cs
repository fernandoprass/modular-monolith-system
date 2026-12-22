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
      var repository = new LookupQueryRepository(db);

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
      var repository = new LookupQueryRepository(db);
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

   private sealed class ItemsDbContext(DbContextOptions<SharedDbContext> options) : SharedDbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         // This test checks query behavior, not PostgreSQL mappings.
         modelBuilder.Ignore<Parameter>();
         modelBuilder.Ignore<ParameterOverride>();
         modelBuilder.Ignore<LookupType>();
         modelBuilder.Entity<Lookup>().Ignore(x => x.Metadata);
         modelBuilder.Entity<Lookup>().HasMany(x => x.Translations).WithOne().HasForeignKey(x => x.LookupId);
         modelBuilder.Entity<Lookup>().HasOne(x => x.Parent).WithMany(x => x.Children).HasForeignKey(x => x.ParentId);
      }

      protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) { }
   }
}

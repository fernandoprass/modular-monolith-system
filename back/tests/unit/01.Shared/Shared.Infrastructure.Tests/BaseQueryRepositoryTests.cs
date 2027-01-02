using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.QueryRepositories;

namespace Shared.Infrastructure.Tests;

public class BaseQueryRepositoryTests
{
   [Theory]
   [InlineData(false, false, false)]
   [InlineData(true, false, true)]
   [InlineData(false, true, true)]
   [InlineData(true, true, true)]
   public void OnlyAdministratorsCanSelectAnotherUser(bool systemAdmin, bool organizationAdmin, bool canSelect)
   {
      using var db = new DbContext(new DbContextOptionsBuilder().Options);
      var caller = Substitute.For<IUserContext>();
      caller.UserId.Returns(Guid.NewGuid());
      caller.IsSystemAdmin.Returns(systemAdmin);
      caller.IsOrganizationAdmin.Returns(organizationAdmin);
      var requestedId = Guid.NewGuid();
      var repository = new ScopedRepository(db, caller);

      repository.ResolveUserId(requestedId).Should().Be(canSelect ? requestedId : caller.UserId);
   }

   [Theory]
   [InlineData(false, false)]
   [InlineData(false, true)]
   [InlineData(true, false)]
   public async Task OrganizationFiltersDistinguishGlobalOwnAndRequestedRecords(bool systemAdmin, bool organizationAdmin)
   {
      var ct = TestContext.Current.CancellationToken;
      await using var db = new TestContextDb(new DbContextOptionsBuilder<TestContextDb>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var own = Guid.NewGuid();
      var other = Guid.NewGuid();
      db.AddRange(new Row(1, null), new Row(2, own), new Row(3, other));
      db.AddRange(new OwnedRow(2, own), new OwnedRow(3, other));
      await db.SaveChangesAsync(ct);
      db.ChangeTracker.Clear();
      var caller = Substitute.For<IUserContext>();
      caller.OrganizationId.Returns(own);
      caller.IsSystemAdmin.Returns(systemAdmin);
      caller.IsOrganizationAdmin.Returns(organizationAdmin);
      var repository = new ScopedRepository(db, caller);

      var owned = new OwnedRepository(db, caller);
      var ownOnly = await repository.Own().ToListAsync(ct);
      var current = await repository.Current().ToListAsync(ct);
      var visible = await repository.Visible().ToListAsync(ct);
      var selected = await repository.ForOrganization(other).ToListAsync(ct);

      var ownedCurrent = await owned.Own().ToListAsync(ct);
      var ownedVisible = await owned.Visible().ToListAsync(ct);
      var ownedSelected = await owned.ForOrganization(other).ToListAsync(ct);

      ownOnly.Should().ContainSingle().Which.OrganizationId.Should().Be(own);
      current.Select(x => x.Id).Should().BeEquivalentTo(new[] { 1, 2 });
      visible.Select(x => x.Id).Should().BeEquivalentTo(systemAdmin ? new[] { 1, 2, 3 } : new[] { 1, 2 });
      selected.Should().ContainSingle().Which.OrganizationId.Should().Be(systemAdmin ? other : own);
      ownedCurrent.Should().ContainSingle().Which.OrganizationId.Should().Be(own);
      ownedVisible.Select(x => x.Id).Should().BeEquivalentTo(systemAdmin ? new[] { 2, 3 } : new[] { 2 });
      ownedSelected.Should().ContainSingle().Which.OrganizationId.Should().Be(systemAdmin ? other : own);
      db.ChangeTracker.Entries().Should().BeEmpty();
   }

   private sealed record Row(int Id, Guid? OrganizationId) : IOrganizationScoped;

   private sealed record OwnedRow(int Id, Guid OrganizationId) : IOrganizationOwned;

   private sealed class OwnedRepository(DbContext db, IUserContext caller) : OrganizationOwnedQueryRepository<OwnedRow>(db, caller)
   {
      public IQueryable<OwnedRow> Own() => GetQueryForUserOrganization();
      public IQueryable<OwnedRow> Visible() => GetQueryForAccessibleOrganizations();
      public IQueryable<OwnedRow> ForOrganization(Guid id) => GetQueryForSpecificOrganization(id);
   }

   private sealed class TestContextDb(DbContextOptions<TestContextDb> options) : DbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         modelBuilder.Entity<Row>();
         modelBuilder.Entity<OwnedRow>();
      }
   }

   private sealed class ScopedRepository(DbContext db, IUserContext caller) : OrganizationScopedQueryRepository<Row>(db, caller)
   {
      public IQueryable<Row> Own() => GetQueryForUserOrganization();
      public IQueryable<Row> Current() => GetQueryForCurrentAndGlobalOrganization();
      public IQueryable<Row> Visible() => GetQueryForAccessibleOrganizations();
      public IQueryable<Row> ForOrganization(Guid id) => GetQueryForSpecificOrganization(id);
      public Guid ResolveUserId(Guid requestedId) => GetUserIdWithSecurityContext(requestedId);
   }
}

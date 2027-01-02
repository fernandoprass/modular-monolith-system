using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Infrastructure.QueryRepositories;

namespace Shared.Infrastructure.Tests;

public class ParameterPaginationTests
{
   [Theory]
   [InlineData(2, 2, 2, 2, 2, "Charlie")]
   [InlineData(0, 0, 1, SharedConst.Pagination.DefaultPageSize, 1, "Alpha,Bravo,Charlie")]
   [InlineData(1, 999, 1, SharedConst.Pagination.MaxPageSize, 1, "Alpha,Bravo,Charlie")]
   [InlineData(3, 2, 3, 2, 2, "")]
   [InlineData(int.MaxValue, 2, int.MaxValue, 2, 2, "")]
   public async Task ReturnsOnlyTheRequestedPageOfFilteredParameters(int number, int size,
      int expectedNumber, int expectedSize, int expectedPages, string expectedNames)
   {
      var ct = TestContext.Current.CancellationToken;
      await using var db = new ParameterContext(new DbContextOptionsBuilder<SharedDbContext>()
         .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
      var caller = Substitute.For<IUserContext>();
      caller.IsSystemAdmin.Returns(true);
      var repository = new ParameterQueryRepository(db, caller);
      Parameter Create(string module, string name) => Parameter.Create(module, "Group", name, name, name,
         ParameterType.String, name, null, null, null, null, ParameterOverrideType.None);
      db.Parameters.AddRange(Create("IAM", "Charlie"), Create("Other", "Delta"),
         Create("IAM", "Bravo"), Create("IAM", "Alpha"));
      await db.SaveChangesAsync(ct);

      var page = await repository.GetAsync(new("IAM", null, null, null, null, number, size), ct);

      page.Items.Select(x => x.Name).Should().Equal(expectedNames.Split(',', StringSplitOptions.RemoveEmptyEntries));
      page.PageNumber.Should().Be(expectedNumber);
      page.PageSize.Should().Be(expectedSize);
      page.TotalCount.Should().Be(3);
      page.TotalPages.Should().Be(expectedPages);
   }

   private sealed class ParameterContext(DbContextOptions<SharedDbContext> options) : SharedDbContext(options)
   {
      protected override void OnModelCreating(ModelBuilder modelBuilder)
      {
         modelBuilder.Ignore<Lookup>();
         modelBuilder.Ignore<LookupTranslation>();
         modelBuilder.Ignore<ParameterOverride>();
         modelBuilder.Entity<Parameter>().Ignore(x => x.ParameterOwners);
      }

      protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) { }
   }
}

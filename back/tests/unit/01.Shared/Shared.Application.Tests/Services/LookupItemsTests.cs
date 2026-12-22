using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Application.Validators;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;
using Shared.Domain.Interfaces;

namespace Shared.Application.Tests.Services;

public class LookupItemsTests
{
   private readonly ILookupQueryRepository _queries = Substitute.For<ILookupQueryRepository>();
   private readonly IUserContext _user = Substitute.For<IUserContext>();

   private LookupService CreateService()
   {
      var publisher = Substitute.For<IEventPublisher>();
      return new(Substitute.For<ISharedUnitOfWork>(), Substitute.For<ILookupRepository>(), _queries,
         new LookupValidator(), _user, publisher, new LookupAuditLogger(publisher, _user));
   }

   [Theory]
   [InlineData(false, true)]
   [InlineData(false, false)]
   [InlineData(true, true)]
   [InlineData(true, false)]
   public async Task ExistsAsyncAlwaysUsesTheCallersOrganization(bool isSystemAdmin, bool exists)
   {
      var id = Guid.NewGuid();
      var organizationId = Guid.NewGuid();
      var token = TestContext.Current.CancellationToken;
      _user.OrganizationId.Returns(organizationId);
      _user.IsSystemAdmin.Returns(isSystemAdmin);
      _queries.ExistsAsync(id, organizationId, token).Returns(exists);

      var result = await CreateService().ExistsAsync(id, token);

      result.Should().Be(exists);
      await _queries.Received(1).ExistsAsync(id, organizationId, token);
   }

   [Theory]
   [InlineData("", 25, "en-US")]
   [InlineData("country", 0, "en-US")]
   [InlineData("country", -1, "en-US")]
   [InlineData("country", 25, "invalid")]
   public async Task InvalidRequestIsRejected(string type, int take, string language)
   {
      var result = await CreateService().GetItemsAsync(new(type, Take: take, LanguageCode: language), TestContext.Current.CancellationToken);
      result.HasError.Should().BeTrue();
      _queries.ReceivedCalls().Should().BeEmpty();
   }

   [Fact]
   public async Task NormalizesRequestAndReturnsTypeSettings()
   {
      var organizationId = Guid.NewGuid();
      _user.OrganizationId.Returns(organizationId);
      _user.Language.Returns("pt-BR");
      var type = new LookupTypeDto("country", null, true, LookupCodeFormat.Text, 3, null, false,
         LookupCodeGenerationMode.Manual, SortedBy: LookupSortBy.Value, ShowCode: true);
      _queries.GetTypeAsync("country", Arg.Any<CancellationToken>()).Returns(type);
      _queries.GetItemsAsync(Arg.Any<LookupItemsRequest>(), organizationId, LookupSortBy.Value, Arg.Any<CancellationToken>())
         .Returns(Array.Empty<LookupItemDto>());

      var result = await CreateService().GetItemsAsync(new(" Country ", Search: " Brazil ", Take: 500), TestContext.Current.CancellationToken);

      result.IsSuccess.Should().BeTrue();
      result.Data!.Type.Should().Be(type);
      result.Data.LanguageCode.Should().Be("pt-BR");
      result.Data.Parent.Should().BeNull();
      await _queries.Received(1).GetItemsAsync(Arg.Is<LookupItemsRequest>(r => r.Type == "country" &&
         r.Search == "Brazil" && r.Take == 200 && r.LanguageCode == "pt-BR"), organizationId, LookupSortBy.Value, TestContext.Current.CancellationToken);
   }

   [Fact]
   public async Task ParentUsesLocalizedProjectionAndCurrentOrganizationScope()
   {
      var parentId = Guid.NewGuid();
      var organizationId = Guid.NewGuid();
      _user.OrganizationId.Returns(organizationId);
      _user.Language.Returns("es-ES");
      _queries.GetTypeAsync("country-subdivision", Arg.Any<CancellationToken>()).Returns(
         new LookupTypeDto("country-subdivision", "country", false, LookupCodeFormat.Text, 2, null, false, LookupCodeGenerationMode.Manual));
      _queries.GetParentAsync(parentId, "es-ES", organizationId, Arg.Any<CancellationToken>()).Returns(
         new LookupParentDto(parentId, "BRA", "Brazil", "country"));
      _queries.GetItemsAsync(Arg.Any<LookupItemsRequest>(), organizationId, LookupSortBy.Code, Arg.Any<CancellationToken>())
         .Returns(Array.Empty<LookupItemDto>());

      var result = await CreateService().GetItemsAsync(new("country-subdivision", ParentId: parentId), TestContext.Current.CancellationToken);

      result.Data!.Parent.Should().Be(new LookupParentDto(parentId, "BRA", "Brazil", "country"));
      result.Data.LanguageCode.Should().Be("es-ES");
   }

   [Fact]
   public async Task InaccessibleParentIsRejected()
   {
      _queries.GetTypeAsync("country-subdivision", Arg.Any<CancellationToken>()).Returns(
         new LookupTypeDto("country-subdivision", "country", false, LookupCodeFormat.Text, 2, null, false, LookupCodeGenerationMode.Manual));
      var result = await CreateService().GetItemsAsync(new("country-subdivision", ParentId: Guid.NewGuid()), TestContext.Current.CancellationToken);
      result.HasError.Should().BeTrue();
      await _queries.DidNotReceive().GetItemsAsync(Arg.Any<LookupItemsRequest>(), Arg.Any<Guid>(), Arg.Any<LookupSortBy>(), Arg.Any<CancellationToken>());
   }

   [Fact]
   public async Task UnknownTypeIsRejected()
   {
      var result = await CreateService().GetItemsAsync(new("unknown"), TestContext.Current.CancellationToken);
      result.HasError.Should().BeTrue();
   }
}

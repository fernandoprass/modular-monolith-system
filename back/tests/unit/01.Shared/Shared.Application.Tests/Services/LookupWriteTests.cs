using Shared.Domain.Catalogs;
using Shared.Domain.ValueObjects;
using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Application.Validators;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Entities;
using Shared.Domain.Enums;
using Shared.Domain.Events;
using Shared.Domain.Interfaces;

namespace Shared.Application.Tests.Services;

public class LookupWriteTests
{
   private readonly ILookupRepository _repository = Substitute.For<ILookupRepository>();
   private readonly ILookupQueryRepository _queries = Substitute.For<ILookupQueryRepository>();
   private readonly ISharedUnitOfWork _uow = Substitute.For<ISharedUnitOfWork>();
   private readonly IUserContext _user = Substitute.For<IUserContext>();
   private readonly IEventPublisher _publisher = Substitute.For<IEventPublisher>();
   private readonly ILookupWriteTransaction _transaction = Substitute.For<ILookupWriteTransaction>();
   private static CancellationToken Token => TestContext.Current.CancellationToken;
   private static LookupTranslationRequest Translation(string code = "ABC") => new("en-US", code, "Value", null, true);

   public LookupWriteTests()
   {
      _user.OrganizationId.Returns(Guid.NewGuid());
      _repository.BeginWriteAsync(Arg.Any<CancellationToken>()).Returns(_transaction);
   }

   private LookupTypeDefinition _definition = Definition();
   private static LookupTypeDefinition Definition(bool editable = true, string? parent = null, LookupCodeFormat format = LookupCodeFormat.Text) =>
      new("test", parent, editable, format, 3, null, false, LookupCodeGenerationMode.Manual);
   private LookupService Service() => new(_uow, _repository, _queries, new LookupValidator(), _user,
      new EventLogger(_publisher, _user), new LookupTypeCatalog([.. LookupTypeCatalog.Default.All, _definition]));
   private LookupCreateRequest Request(Guid? parent = null) => new("test", parent, _user.OrganizationId, true, [Translation()]);

   [Theory]
   [InlineData(false, false)]
   [InlineData(true, false)]
   public async Task ProtectedTypeRejectsEveryWriteIncludingSystemAdmin(bool admin, bool expectedSuccess)
   {
      _user.IsSystemAdmin.Returns(admin);
      _definition = Definition(editable: false);
      var lookup = Lookup.Create(Request());
      _repository.GetByIdAsync(lookup.Id, Token).Returns(lookup);
      (await Service().CreateAsync(Request(), Token)).IsSuccess.Should().Be(expectedSuccess);
      (await Service().UpdateAsync(lookup.Id, new(null, true, [Translation()], Revision: lookup.Revision), Token)).IsSuccess.Should().Be(expectedSuccess);
      (await Service().DeleteAsync(lookup.Id, Token)).IsSuccess.Should().Be(expectedSuccess);
      await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
   }

   [Theory]
   [InlineData(false)]
   [InlineData(true)]
   public async Task ProtectedDescendantsPreventCascadeDeletionForEveryone(bool admin)
   {
      _user.IsSystemAdmin.Returns(admin);
      var lookup = Lookup.Create(Request());
      _repository.GetByIdAsync(lookup.Id, Token).Returns(lookup);
      _repository.HasProtectedDescendantsAsync(lookup.Id, Token).Returns(true);

      (await Service().DeleteAsync(lookup.Id, Token)).HasError.Should().BeTrue();
      await _repository.DidNotReceive().DeleteAsync(lookup.Id, Token);
      await _uow.DidNotReceive().SaveChangesAsync(Token);
   }

   [Fact]
   public async Task UnknownTypeIsRejected()
   {
      var result = await Service().CreateAsync(Request() with { Type = "unknown" }, Token);
      result.HasError.Should().BeTrue();
      await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
   }

   [Theory]
   [InlineData(null, true, "test")]
   [InlineData("country", false, "country")]
   [InlineData("country", true, "test")]
   public async Task InvalidConfiguredParentIsRejected(string? parentType, bool hasParent, string actualType)
   {
      _definition = Definition(parent: parentType);
      var parent = Lookup.Create(Request() with { Type = actualType });
      _repository.GetByIdAsync(parent.Id, Token).Returns(parent);
      var result = await Service().CreateAsync(Request(hasParent ? parent.Id : null), Token);
      result.HasError.Should().BeTrue();
      await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
   }

   [Theory]
   [InlineData("1234", LookupCodeFormat.Text)]
   [InlineData("ABC", LookupCodeFormat.Numeric)]
   public async Task CodeMustMatchConfiguredFormatAndLength(string code, LookupCodeFormat format)
   {
      _definition = Definition(format: format);
      var result = await Service().CreateAsync(Request() with { Translations = [Translation(code)] }, Token);
      result.HasError.Should().BeTrue();
   }

   [Fact]
   public async Task DuplicateImmutableCodeIsRejectedEvenWithDifferentTranslationLanguages()
   {
      _repository.HasDuplicateCodeAsync("test", null, _user.OrganizationId, "ABC", null, Token).Returns(true);
      (await Service().CreateAsync(Request(), Token)).HasError.Should().BeTrue();
      await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
   }

   [Fact]
   public async Task StaleUpdateCannotRemoveANewTranslation()
   {
      var lookup = Lookup.Create(Request());
      var oldRevision = lookup.Revision;
      lookup.Update(new(null, true, [Translation(), new("pt-BR", "ABC", "Valor", null, true)]));
      _repository.GetByIdAsync(lookup.Id, Token).Returns(lookup);
      var result = await Service().UpdateAsync(lookup.Id, new(null, false, [Translation()], Revision: oldRevision), Token);
      result.Messages.Should().Contain(m => m.Code == "LookupConcurrencyError");
      lookup.Translations.Should().HaveCount(2);
      await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
   }

   [Fact]
   public async Task GlobalLookupAuditDoesNotInheritTheAdministratorsOrganization()
   {
      _user.IsSystemAdmin.Returns(true);
      var result = await Service().CreateAsync(Request() with { OrganizationId = null }, Token);

      result.Data.Should().NotBeNull();
      await _publisher.Received(1).PublishAuditLogEventAsync(Arg.Is<AuditLogEvent>(e =>
         e.OrganizationId == Guid.Empty && e.TargetId == result.Data!.Id &&
         e.PrivacyLevel == AuditPrivacyLevel.Medium && e.RetentionPolicy == RetentionPolicy.Standard), Token);
   }

   [Fact]
   public async Task AuditIsPublishedAfterSaveAndCommit()
   {
      (await Service().CreateAsync(Request(), Token)).IsSuccess.Should().BeTrue();
      Received.InOrder(() =>
      {
         _uow.SaveChangesAsync(Token);
         _transaction.CommitAsync(Token);
         _publisher.PublishAuditLogEventAsync(Arg.Any<AuditLogEvent>(), Token);
      });
   }

   [Fact]
   public async Task ForeignReadScopeIsRejectedForTenantAndAllowedForAdmin()
   {
      var request = new LookupSearchRequest(OrganizationId: Guid.NewGuid());
      (await Service().GetAsync(request, Token)).HasError.Should().BeTrue();
      await _queries.DidNotReceive().GetAsync(Arg.Any<LookupSearchRequest>(), Arg.Any<Guid?>(), Token);
      _user.IsSystemAdmin.Returns(true);
      await Service().GetAsync(request, Token);
      await _queries.Received(1).GetAsync(Arg.Is<LookupSearchRequest>(r => r.OrganizationId == request.OrganizationId), null, Token);
   }
}

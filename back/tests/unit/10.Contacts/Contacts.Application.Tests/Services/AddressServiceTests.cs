using FluentAssertions;
using Contacts.Domain.DTOs.Responses;
using Contacts.Application.Validators;
using Contacts.Domain;
using Contacts.Domain.Entities;
using Shared.Domain;
using Shared.Domain.Enums;
using Contacts.Application.Services;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Interfaces;
using Contacts.Domain.QueryRepositories;
using NSubstitute;
using Shared.Application.Contracts;

namespace Contacts.Application.Tests.Services;

public sealed class AddressServiceTests
{
   private readonly IContactsUnitOfWork _unitOfWork = Substitute.For<IContactsUnitOfWork>();
   private readonly IAddressQueryRepository _queryRepository = Substitute.For<IAddressQueryRepository>();
   private readonly IUserContext _userContext = Substitute.For<IUserContext>();
   private readonly IEventLogger _eventLogger = Substitute.For<IEventLogger>();

   private AddressService CreateSut() =>
      new(
         _unitOfWork, new AddressValidator(),
         _queryRepository, _userContext, _eventLogger);

   [Fact]
   public async Task ExistsAsync_DelegatesToQueryRepository()
   {
      var ct = TestContext.Current.CancellationToken;
      var id = Guid.NewGuid();
      _queryRepository.ExistsAsync(id, ct).Returns(true);

      var sut = CreateSut();
      var result = await sut.ExistsAsync(id, ct);

      result.Should().BeTrue();
      await _queryRepository.Received(1).ExistsAsync(id, ct);
   }

   [Fact]
   public async Task GetAsync_DelegatesToQueryRepository()
   {
      var ct = TestContext.Current.CancellationToken;
      var request = new AddressSearchRequest();
      var sut = CreateSut();

      await sut.GetAsync(request, ct);

      await _queryRepository.Received(1).GetAsync(request, ct);
   }

   [Fact]
   public async Task GetByIdAsync_HidesAnotherOrganizationsRecord()
   {
      var ct = TestContext.Current.CancellationToken;
      var id = Guid.NewGuid();
      _userContext.OrganizationId.Returns(Guid.NewGuid());
      _queryRepository.GetByIdAsync(id, ct).Returns(new AddressDto(id, Guid.NewGuid()));

      var result = await CreateSut().GetByIdAsync(id, ct);

      result.Should().BeNull();
   }
   [Theory]
   [InlineData(SharedConst.Logger.Action.Create)]
   [InlineData(SharedConst.Logger.Action.Update)]
   [InlineData(SharedConst.Logger.Action.Delete)]
   public async Task WriteAsync_CommitsOwnedRecord(string action)
   {
      var ct = TestContext.Current.CancellationToken;
      var organizationId = Guid.NewGuid();
      _userContext.OrganizationId.Returns(organizationId);
      var entity = Address.Create(organizationId);
      var repository = _unitOfWork.Addresses;
      repository.GetByIdAsync(entity.Id, ct).Returns(entity);
      var sut = CreateSut();
      Guid targetId = entity.Id;

      switch (action)
      {
         case SharedConst.Logger.Action.Create:
            var created = await sut.CreateAsync(new(), ct);
            created.IsSuccess.Should().BeTrue();
            created.Data!.OrganizationId.Should().Be(organizationId);
            targetId = created.Data.Id;
            await repository.Received(1).AddAsync(Arg.Is<Address>(x => x.Id == targetId), ct);
            break;
         case SharedConst.Logger.Action.Update:
            (await sut.UpdateAsync(entity.Id, new(), ct)).IsSuccess.Should().BeTrue();
            repository.Received(1).Update(entity);
            break;
         case SharedConst.Logger.Action.Delete:
            (await sut.DeleteAsync(entity.Id, ct)).IsSuccess.Should().BeTrue();
            await repository.Received(1).DeleteAsync(entity.Id, ct);
            break;
      }

      await _unitOfWork.Received(1).SaveChangesAsync(ct);
      Received.InOrder(() =>
      {
         _unitOfWork.SaveChangesAsync(ct);
         _eventLogger.LogAuditAsync(
            ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.Addresses, action,
            AuditPrivacyLevel.High, RetentionPolicy.Standard, Arg.Any<string>(),
            targetId, organizationId: organizationId, cancellationToken: ct);
      });
   }

   [Fact]
   public async Task DeleteAsync_DeniesAnotherOrganizationsRecord()
   {
      var ct = TestContext.Current.CancellationToken;
      var entity = Address.Create(Guid.NewGuid());
      _userContext.OrganizationId.Returns(Guid.NewGuid());
      _unitOfWork.Addresses.GetByIdAsync(entity.Id, ct).Returns(entity);

      var result = await CreateSut().DeleteAsync(entity.Id, ct);

      result.HasError.Should().BeTrue();
      await _unitOfWork.Addresses.DidNotReceive().DeleteAsync(entity.Id, ct);
      await _unitOfWork.DidNotReceive().SaveChangesAsync(ct);
   }
}

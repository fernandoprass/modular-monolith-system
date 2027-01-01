using Contacts.Application.Orchestrators;
using Contacts.Application.Services;
using Contacts.Application.Validators;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.Entities;
using Contacts.Domain.Enums;
using Contacts.Domain.Interfaces;
using Contacts.Domain.QueryRepositories;
using FluentAssertions;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Domain.Enums;
using Actions = Shared.Domain.SharedConst.Logger.Action;

namespace Contacts.Application.Tests.Orchestrators;

public sealed class PersonOrchestratorTests
{
   private readonly IContactsUnitOfWork _work = Substitute.For<IContactsUnitOfWork>();
   private readonly IUserContext _user = Substitute.For<IUserContext>();
   private readonly IEventLogger _logger = Substitute.For<IEventLogger>();
   private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
   private readonly PersonOrchestrator _sut;
   private readonly Person _person;
   private readonly AddressInputDto _input = new("Main Street", "5", "Unit A", "D01", "Central",
      Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

   public PersonOrchestratorTests()
   {
      _user.OrganizationId.Returns(Guid.NewGuid());
      _person = Person.Create(PersonType.Individual, "Original", DocumentType.Other, "DOC", "",
         "original@example.com", Guid.NewGuid(), _user.OrganizationId);
      _work.People.GetByIdAsync(_person.Id, _ct).Returns(_person);
      _sut = new PersonOrchestrator(
         new PersonService(Substitute.For<IPersonQueryRepository>(), new PersonValidator(), _user, _logger),
         new AddressService(new AddressValidator(), Substitute.For<IAddressQueryRepository>()),
         _work, _user, _logger);
   }

   private PersonCreateRequest CreateRequest() => new(_person.Type, "Jane Doe", _person.DocumentType,
      "DOC", "123", "jane@example.com", _person.CountryLkpId, _input);

   private PersonUpdateRequest UpdateRequest() => new(_person.Type, "Updated", _person.DocumentType,
      "DOC", "123", "updated@example.com", _person.CountryLkpId, _input);

   private Address AttachAddress()
   {
      var address = Address.Create(_person.Id, "Old Street", "1", "", "", "D02",
         Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
      _person.Addresses.Add(address);
      return address;
   }

   [Fact]
   public async Task Create_LinksBothRecordsAndAuditsAfterOneSave()
   {
      var result = await _sut.CreateAsync(CreateRequest(), _ct);

      var dto = result.Data!;
      dto.Address.Should().BeEquivalentTo(_input);
      dto.Address!.PersonId.Should().Be(dto.Id);
      await _work.People.Received(1).AddAsync(Arg.Is<Person>(p => p.Id == dto.Id), _ct);
      await _work.Addresses.Received(1).AddAsync(Arg.Is<Address>(a => a.PersonId == dto.Id), _ct);
      VerifyCommit(dto.Id, Actions.Create, dto.Address.Id, Actions.Create);
   }

   [Theory]
   [InlineData(true)]
   [InlineData(false)]
   public async Task Update_PreservesExistingAddressIdOrAddsMissingAddress(bool hasAddress)
   {
      var original = hasAddress ? AttachAddress() : null;
      var result = await _sut.UpdateAsync(_person.Id, UpdateRequest(), _ct);

      result.Data!.Name.Should().Be("Updated");
      var address = result.Data.Address!;
      address.Should().BeEquivalentTo(_input);
      address.PersonId.Should().Be(_person.Id);
      if (original is not null)
      {
         address.Id.Should().Be(original.Id);
         await _work.Addresses.DidNotReceive().AddAsync(Arg.Any<Address>(), _ct);
      }
      else
      {
         await _work.Addresses.Received(1).AddAsync(Arg.Is<Address>(a => a.Id == address.Id), _ct);
      }
      VerifyCommit(_person.Id, Actions.Update, address.Id, hasAddress ? Actions.Update : Actions.Create);
   }

   [Fact]
   public async Task Update_MergesValidationFailuresBeforeChangingEitherRecord()
   {
      var original = AttachAddress();
      var request = UpdateRequest() with { Name = "X", Address = _input with { CityLkpId = Guid.Empty } };
      var result = await _sut.UpdateAsync(_person.Id, request, _ct);

      result.Messages.Should().HaveCountGreaterThanOrEqualTo(2);
      _person.Name.Should().Be("Original");
      original.Street.Should().Be("Old Street");
      await _work.DidNotReceive().SaveChangesAsync(_ct);
   }

   [Fact]
   public async Task Create_RequiresAddress()
   {
      var result = await _sut.CreateAsync(CreateRequest() with { Address = null! }, _ct);
      result.Messages.Should().NotBeEmpty();
      await _work.People.DidNotReceive().AddAsync(Arg.Any<Person>(), _ct);
      await _work.DidNotReceive().SaveChangesAsync(_ct);
   }

   [Fact]
   public async Task ForeignOrganization_CannotUpdateOrDelete()
   {
      _user.OrganizationId.Returns(Guid.NewGuid());
      var address = AttachAddress();
      (await _sut.UpdateAsync(_person.Id, UpdateRequest(), _ct)).HasError.Should().BeTrue();
      (await _sut.DeleteAsync(_person.Id, _ct)).HasError.Should().BeTrue();
      address.Street.Should().Be("Old Street");
      await _work.Addresses.DidNotReceive().DeleteAsync(address.Id, _ct);
      await _work.DidNotReceive().SaveChangesAsync(_ct);
   }

   [Fact]
   public async Task Delete_RemovesDependentAndPersonTogether()
   {
      var address = AttachAddress();
      await _sut.DeleteAsync(_person.Id, _ct);
      Received.InOrder(() =>
      {
         _work.Addresses.DeleteAsync(address.Id, _ct);
         _work.People.DeleteAsync(_person.Id, _ct);
         _work.SaveChangesAsync(_ct);
      });
      VerifyCommit(_person.Id, Actions.Delete, address.Id, Actions.Delete);
   }

   [Fact]
   public async Task FailedSave_DoesNotPublishSuccessAudits()
   {
      _work.SaveChangesAsync(_ct).Returns(Task.FromException<int>(new InvalidOperationException()));
      var act = () => _sut.CreateAsync(CreateRequest(), _ct);
      await act.Should().ThrowAsync<InvalidOperationException>();
      _logger.ReceivedCalls().Should().BeEmpty();
   }

   private void VerifyCommit(Guid personId, string personAction, Guid addressId, string addressAction)
   {
      _work.Received(1).SaveChangesAsync(_ct);
      var organizationId = _user.OrganizationId;
      Received.InOrder(() =>
      {
         _work.SaveChangesAsync(_ct);
         _logger.LogAuditAsync(ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.People,
            personAction, AuditPrivacyLevel.High, RetentionPolicy.Standard, Arg.Any<string>(),
            personId, organizationId: organizationId, cancellationToken: _ct);
         _logger.LogAuditAsync(ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.Addresses,
            addressAction, AuditPrivacyLevel.High, RetentionPolicy.Standard, Arg.Any<string>(),
            addressId, organizationId: organizationId, cancellationToken: _ct);
      });
   }
}

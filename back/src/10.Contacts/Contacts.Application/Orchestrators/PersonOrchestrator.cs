using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;
using Contacts.Domain.Interfaces;
using Contacts.Domain.Mappers;
using Contacts.Domain.Messages;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain.Enums;
using Shared.Domain.Messages;
using Actions = Shared.Domain.SharedConst.Logger.Action;

namespace Contacts.Application.Orchestrators;

public sealed class PersonOrchestrator(
   IPersonService people,
   IAddressService addresses,
   IContactsUnitOfWork unitOfWork,
   IUserContext userContext,
   IEventLogger eventLogger) : BaseService(userContext, eventLogger), IPersonOrchestrator
{
   public Task<Result<PersonDto>> CreateAsync(PersonCreateRequest request, CancellationToken cancellationToken = default) =>
      ExecuteIfUserOwnsAsync(_userContext.OrganizationId, async ct =>
      {
         var validation = Result.Merge(
            await people.ValidateCreateAsync(request, ct), addresses.ValidateInput(request.Address));
         if (validation.HasError)
         {
            return Result<PersonDto>.Failure(validation.Messages);
         }

         var person = Person.Create(request.Type, request.Name, request.DocumentType, request.DocumentNumber,
            request.Phone, request.Email, request.CountryLkpId, _userContext.OrganizationId);
         await unitOfWork.People.AddAsync(person, ct);
         var address = await AddAddressAsync(person.Id, request.Address, ct);

         await unitOfWork.SaveChangesAsync(ct);
         await PublishPersonAuditLogAsync(person, Actions.Create, address, Actions.Create, ct);

         return new Result<PersonDto>(person.ToPersonDto(address),
            [ContactsTranslatedMessagesProvider.Instance.CreatedSuccess(ContactsConst.Message.Variable.Person)]);
      }, cancellationToken);

   public async Task<Result<PersonDto>> UpdateAsync(
      Guid id, PersonUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var person = await unitOfWork.People.GetByIdAsync(id, cancellationToken);
      if (person is null)
      {
         return Result<PersonDto>.Failure(new NotFoundError(ContactsConst.Entity.Person));
      }

      return await ExecuteIfUserOwnsAsync(person.OrganizationId, async ct =>
      {
         var input = request.Address;
         var validation = Result.Merge(await people.ValidateUpdateAsync(person, request, ct), addresses.ValidateInput(input));
         if (validation.HasError)
         {
            return Result<PersonDto>.Failure(validation.Messages);
         }

         person.Update(request.Type, request.Name, request.DocumentType, request.DocumentNumber,
            request.Phone, request.Email, request.CountryLkpId);
         unitOfWork.People.Update(person);

         var address = person.Addresses.SingleOrDefault();
         var addressAction = address is null ? Actions.Create : Actions.Update;
         if (address is null)
         {
            address = await AddAddressAsync(id, input, ct);
         }
         else
         {
            address.Update(input.Street, input.Number, input.Complement, input.Neighborhood,
               input.PostalCode, input.CountryLkpId, input.CountrySubdivisionLkpId, input.CityLkpId);
            unitOfWork.Addresses.Update(address);
         }

         await unitOfWork.SaveChangesAsync(ct);
         await PublishPersonAuditLogAsync(person, Actions.Update, address, addressAction, ct);

         return new Result<PersonDto>(person.ToPersonDto(address),
            [ContactsTranslatedMessagesProvider.Instance.UpdatedSuccess(ContactsConst.Message.Variable.Person)]);
      }, cancellationToken);
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var person = await unitOfWork.People.GetByIdAsync(id, cancellationToken);
      if (person is null)
      {
         return Result.Failure(new NotFoundError(ContactsConst.Entity.Person));
      }

      return await ExecuteIfUserOwnsAsync(person.OrganizationId, async ct =>
      {
         var address = person.Addresses.SingleOrDefault();
         if (address is not null)
         {
            await unitOfWork.Addresses.DeleteAsync(address.Id, ct);
         }

         await unitOfWork.People.DeleteAsync(id, ct);
         await unitOfWork.SaveChangesAsync(ct);
         await PublishPersonAuditLogAsync(person, Actions.Delete, address, Actions.Delete, ct);
         return Result.Success(ContactsTranslatedMessagesProvider.Instance.DeletedSuccess(ContactsConst.Message.Variable.Person));
      }, cancellationToken);
   }

   private async Task<Address> AddAddressAsync(Guid personId, AddressInputDto input, CancellationToken cancellationToken = default)
   {
      var address = Address.Create(personId, input.Street, input.Number, input.Complement, input.Neighborhood,
         input.PostalCode, input.CountryLkpId, input.CountrySubdivisionLkpId, input.CityLkpId);
      await unitOfWork.Addresses.AddAsync(address, cancellationToken);
      return address;
   }

   private async Task PublishPersonAuditLogAsync(Person person, string action, Address? address,
      string addressAction, CancellationToken cancellationToken = default)
   {
      await _eventLogger.LogAuditAsync(ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.People,
         action, AuditPrivacyLevel.High, RetentionPolicy.Standard, $"Person {action}",
         targetId: person.Id, organizationId: person.OrganizationId, cancellationToken: cancellationToken);
      if (address is not null)
      {
         await _eventLogger.LogAuditAsync(ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.Addresses,
            addressAction, AuditPrivacyLevel.High, RetentionPolicy.Standard, $"Address {addressAction}",
            targetId: address.Id, organizationId: person.OrganizationId, cancellationToken: cancellationToken);
      }
   }
}

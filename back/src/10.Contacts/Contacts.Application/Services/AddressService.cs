using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;
using Contacts.Domain.Interfaces;
using Contacts.Domain.Mappers;
using Contacts.Domain.Messages;
using Contacts.Domain.QueryRepositories;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain;
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Enums;
using Shared.Domain.Messages;
namespace Contacts.Application.Services;

public sealed class AddressService(
   IContactsUnitOfWork unitOfWork,
   IAddressValidator validator,
   IAddressQueryRepository queryRepository,
   IUserContext userContext,
   IEventLogger eventLogger) : BaseService(userContext, eventLogger), IAddressService
{
   private readonly IContactsUnitOfWork _unitOfWork = unitOfWork;
   private readonly IAddressValidator _validator = validator;
   private readonly IAddressQueryRepository _queryRepository = queryRepository;

   public async Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var item = await _queryRepository.GetByIdAsync(id, cancellationToken);
      return item;
   }

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      _queryRepository.ExistsAsync(id, cancellationToken);

   public async Task<Result<AddressDto>> CreateAsync(
      AddressCreateRequest request,
      CancellationToken cancellationToken = default) =>
      await ExecuteIfUserOwnsAsync(_userContext.OrganizationId, async ct =>
      {
         var validation = _validator.ValidateCreate(request, _userContext.OrganizationId);
         if (validation.HasError)
         {
            return Result<AddressDto>.Failure(validation.Messages);
         }

         var entity = Address.Create(
            request.PersonId,
            request.Street,
            request.Number,
            request.Complement,
            request.Neighborhood,
            request.PostalCode,
            request.CountryLkpId,
            request.CountrySubdivisionLkpId,
            request.CityLkpId
         );

         await _unitOfWork.Addresses.AddAsync(entity, ct);
         await _unitOfWork.SaveChangesAsync(ct);
         await PublishAddressAuditLogAsync(SharedConst.Logger.Action.Create, entity, ct);

         return new Result<AddressDto>(
            entity.ToAddressDto(),
            [ContactsTranslatedMessagesProvider.Instance.CreatedSuccess(ContactsConst.Message.Variable.Address)]);
      }, cancellationToken);

   public async Task<Result> UpdateAsync(
      Guid id,
      AddressUpdateRequest request,
      CancellationToken cancellationToken = default)
   {
      var entity = await _unitOfWork.Addresses.GetByIdAsync(id, cancellationToken);

      var validation = _validator.ValidateUpdate(entity, request);
      if (validation.HasError)
      {
         return Result.Failure(validation.Messages);
      }

      entity!.Update(
         request.Street, 
         request.Number, 
         request.Complement, 
         request.Neighborhood,
         request.PostalCode, 
         request.CountryLkpId, 
         request.CountrySubdivisionLkpId, 
         request.CityLkpId
      );

      _unitOfWork.Addresses.Update(entity);
      await _unitOfWork.SaveChangesAsync(cancellationToken);
      await PublishAddressAuditLogAsync(SharedConst.Logger.Action.Update, entity, cancellationToken);

      return Result.Success(ContactsTranslatedMessagesProvider.Instance.UpdatedSuccess(ContactsConst.Message.Variable.Address));
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var entity = await _unitOfWork.Addresses.GetByIdAsync(id, cancellationToken);

      if (entity is null)
      {
         return Result.Failure(new NotFoundError(ContactsConst.Entity.Address));
      }

      await _unitOfWork.Addresses.DeleteAsync(id, cancellationToken);
      await _unitOfWork.SaveChangesAsync(cancellationToken);
      await PublishAddressAuditLogAsync(SharedConst.Logger.Action.Delete, entity, cancellationToken);

      return Result.Success(
         ContactsTranslatedMessagesProvider.Instance.DeletedSuccess(ContactsConst.Message.Variable.Address));
   }

   private Task PublishAddressAuditLogAsync(string action, Address entity, CancellationToken cancellationToken) =>
      _eventLogger.LogAuditAsync(
         ContactsConst.System.ModuleName, ContactsConst.Logger.Feature.Addresses, action,
         AuditPrivacyLevel.High, RetentionPolicy.Standard,
         $"Address {action}", targetId: entity.Id, organizationId: _userContext.OrganizationId,
         cancellationToken: cancellationToken);
}

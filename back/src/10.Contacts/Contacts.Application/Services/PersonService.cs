using Contacts.Application.Contracts;
using Contacts.Domain;
using Contacts.Domain.Catalogs;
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
using Shared.Domain.DTOs.Responses;
using Shared.Domain.Messages;

namespace Contacts.Application.Services;

public sealed class PersonService(
   IContactsUnitOfWork unitOfWork,
   IPersonQueryRepository queryRepository,
   IPersonValidator validator,
   IUserContext userContext,
   IEventLogger eventLogger) : BaseService(userContext, eventLogger), IPersonService
{
   private readonly IContactsUnitOfWork _unitOfWork = unitOfWork;
   private readonly IPersonQueryRepository _queryRepository = queryRepository;
   private readonly IPersonValidator _validator = validator;

   public async Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var item = await _queryRepository.GetByIdAsync(id, cancellationToken);
      return await ExecuteIfUserOwnSingleObjectAsync(
         item?.OrganizationId,
         _ => Task.FromResult(item),
         cancellationToken);
   }

   public async Task<PagedResultDto<PersonLiteDto>> GetAsync(
      PersonSearchRequest request,
      CancellationToken cancellationToken = default) {
      return await _queryRepository.GetAsync(request, cancellationToken);
   }

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      _queryRepository.ExistsAsync(id, cancellationToken);
   
   public async Task<Result<PersonDto>> CreateAsync(
      PersonCreateRequest request,
      CancellationToken cancellationToken = default) =>
      await ExecuteIfUserOwnsAsync(_userContext.OrganizationId, async ct =>
      {
         var idDocumentNumberUsed = await _queryRepository.IsDocumentNumberUsedAsync(Guid.Empty, request.DocumentTypeId, request.DocumentNumber, ct);

         var validation = _validator.ValidateCreate(request, idDocumentNumberUsed);
         if (validation.HasError)
         {
            return Result<PersonDto>.Failure(validation.Messages);
         }

         var entity = Person.Create(
            request.Type,
            request.Name,
            request.DocumentTypeId,
            request.DocumentNumber,
            request.Phone,
            request.Email,
            request.CountryLkpId,
            _userContext.OrganizationId);

         await _unitOfWork.People.AddAsync(entity, ct);
         await _unitOfWork.SaveChangesAsync(ct);

         return new Result<PersonDto>(
            entity.ToPersonDto(),
            [ContactsTranslatedMessagesProvider.Instance.CreatedSuccess(ContactsConst.Message.Variable.Person)]);
      }, cancellationToken);

   public async Task<Result> UpdateAsync(
      Guid id,
      PersonUpdateRequest request,
      CancellationToken cancellationToken = default)
   {
      var entity = await _unitOfWork.People.GetByIdAsync(id, cancellationToken);

      return await ExecuteIfUserOwnsAsync(entity?.OrganizationId, async ct =>
      {
         var idDocumentNumberUsed = await _queryRepository.IsDocumentNumberUsedAsync(id, request.DocumentTypeId, request.DocumentNumber, ct);

         var validation = _validator.ValidateUpdate(entity, request, idDocumentNumberUsed);
         if (validation.HasError)
         {
            return Result.Failure(validation.Messages);
         }

         entity!.Update(
            request.Type,
            request.Name,
            request.DocumentTypeId,
            request.DocumentNumber,
            request.Phone,
            request.Email,
            request.CountryLkpId);

         _unitOfWork.People.Update(entity);
         await _unitOfWork.SaveChangesAsync(ct);

         return Result.Success(
            ContactsTranslatedMessagesProvider.Instance.UpdatedSuccess(ContactsConst.Message.Variable.Person));
      }, cancellationToken);
   }

   public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var entity = await _unitOfWork.People.GetByIdAsync(id, cancellationToken);

      return await ExecuteIfUserOwnsAsync(entity?.OrganizationId, async ct =>
      {
         if (entity is null)
         {
            return Result.Failure(new NotFoundError(ContactsConst.Entity.Person));
         }

         await _unitOfWork.People.DeleteAsync(id, ct);
         await _unitOfWork.SaveChangesAsync(ct);

         return Result.Success(
            ContactsTranslatedMessagesProvider.Instance.DeletedSuccess(ContactsConst.Message.Variable.Person));
      }, cancellationToken);
   }

   private static readonly Lazy<IReadOnlyList<DocumentTypeDto>> DocumentTypes = new(() => Array.AsReadOnly(
      DocumentTypeCatalog.All.Select(d => new DocumentTypeDto(
         d.Type, d.Code, d.Name, d.DisplayMask, d.InputRegex, d.IsForIndividuals,
         d.IsForCompanies, d.CountryCode, d.ParentType, d.IsActive)).ToArray()));

   public Result<IReadOnlyList<DocumentTypeDto>> GetDocumentTypes() =>
      Result<IReadOnlyList<DocumentTypeDto>>.Success(DocumentTypes.Value);
}

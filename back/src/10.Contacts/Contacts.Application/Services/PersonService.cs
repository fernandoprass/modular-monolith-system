using Contacts.Application.Contracts;
using Contacts.Domain.Catalogs;
using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;
using Contacts.Domain.QueryRepositories;
using Myce.Response;
using Shared.Application.Contracts;
using Shared.Application.Services;
using Shared.Domain.DTOs.Responses;

namespace Contacts.Application.Services;

public sealed class PersonService(
   IPersonQueryRepository queryRepository,
   IPersonValidator validator,
   IUserContext userContext,
   IEventLogger eventLogger) : BaseService(userContext, eventLogger), IPersonService
{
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

   public async Task<Result> ValidateCreateAsync(PersonCreateRequest request, CancellationToken cancellationToken = default)
   {
      var used = await _queryRepository.IsDocumentNumberUsedAsync(
         Guid.Empty, request.DocumentType, request.DocumentNumber, cancellationToken);
      return _validator.ValidateCreate(request, used);
   }

   public async Task<Result> ValidateUpdateAsync(Person person, PersonUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var used = await _queryRepository.IsDocumentNumberUsedAsync(
         person.Id, request.DocumentType, request.DocumentNumber, cancellationToken);
      return _validator.ValidateUpdate(person, request, used);
   }

   private static readonly Lazy<IReadOnlyList<DocumentTypeDto>> DocumentTypes = new(() => Array.AsReadOnly(
      DocumentTypeCatalog.All.Select(d => new DocumentTypeDto(
         d.Type, d.Code, d.Name, d.DisplayMask, d.InputRegex, d.IsForIndividuals,
         d.IsForCompanies, d.CountryCode, d.ParentType, d.IsActive)).ToArray()));

   public Result<IReadOnlyList<DocumentTypeDto>> GetDocumentTypes() =>
      Result<IReadOnlyList<DocumentTypeDto>>.Success(DocumentTypes.Value);
}

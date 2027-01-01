using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Myce.Response;
using Shared.Domain.DTOs.Responses;
using Contacts.Domain.Entities;

namespace Contacts.Application.Contracts;

public interface IPersonService
{
   Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task<PagedResultDto<PersonLiteDto>> GetAsync(PersonSearchRequest request, CancellationToken cancellationToken = default);
   Task<Result> ValidateCreateAsync(PersonCreateRequest request, CancellationToken cancellationToken = default);
   Task<Result> ValidateUpdateAsync(Person person, PersonUpdateRequest request, CancellationToken cancellationToken = default);
   Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

   Result<IReadOnlyList<DocumentTypeDto>> GetDocumentTypes();
}

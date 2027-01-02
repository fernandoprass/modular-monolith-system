using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Entities;
using Contacts.Domain.Enums;
using Contacts.Domain.Mappers;
using Contacts.Domain.QueryRepositories;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain.DTOs.Responses;
using Shared.Infrastructure.QueryRepositories;

namespace Contacts.Infrastructure.QueryRepositories;

public sealed class PersonQueryRepository(ContactsDbContext dbContext, IUserContext userContext)
   : OrganizationOwnedQueryRepository<Person>(dbContext, userContext), IPersonQueryRepository
{
   public async Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      await GetUnrestrictedQuery()
         .Where(x => x.Id == id)
         .Select(x => x.ToPersonDto(x.Addresses.SingleOrDefault()))
         .FirstOrDefaultAsync(cancellationToken);

   public async Task<PagedResultDto<PersonLiteDto>> GetAsync(
      PersonSearchRequest request,
      CancellationToken cancellationToken = default)
   {
      var query = GetQueryForUserOrganization();

      if (request.Type.HasValue)
      {
         query = query.Where(p => p.Type == request.Type);
      }

      if (!string.IsNullOrWhiteSpace(request.Name))
      {
         var pattern = SearchPattern.Contains(request.Name);
         query = query.Where(p => EF.Functions.ILike(p.Name, pattern, SearchPattern.EscapeCharacter));
      }

      if (!string.IsNullOrWhiteSpace(request.Email))
      {
         var pattern = SearchPattern.StartsWith(request.Email);
         query = query.Where(p => EF.Functions.ILike(p.Email, pattern, SearchPattern.EscapeCharacter));
      }

      if (request.DocumentType.HasValue)
      {
         query = query.Where(p => p.DocumentType == request.DocumentType);
      }

      if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
      {
         var pattern = SearchPattern.Contains(request.DocumentNumber);
         query = query.Where(u => EF.Functions.ILike(u.DocumentNumber, pattern, SearchPattern.EscapeCharacter));
      }

      return await query
         .OrderBy(x => x.Name)
         .ThenBy(x => x.Id)
         .Select(x => x.ToPersonLiteDto())
         .ToPagedResultAsync(request.PageNumber, request.PageSize, cancellationToken);
   }

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      GetQueryForUserOrganization().AnyAsync(x => x.Id == id, cancellationToken);

   public Task<bool> IsDocumentNumberUsedAsync(Guid id, DocumentType documentType, string documentNumber, CancellationToken cancellationToken = default) =>
      GetQueryForUserOrganization().AnyAsync(x => x.Id != id &&
         x.DocumentType == documentType && x.DocumentNumber == documentNumber, cancellationToken);
}

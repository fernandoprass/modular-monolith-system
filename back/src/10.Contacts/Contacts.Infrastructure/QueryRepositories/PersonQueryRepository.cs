using Contacts.Domain.DTOs.Requests;
using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Enums;
using Contacts.Domain.Mappers;
using Contacts.Domain.QueryRepositories;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.DTOs.Responses;
using System.Reflection.Metadata;

namespace Contacts.Infrastructure.QueryRepositories;

public sealed class PersonQueryRepository(ContactsDbContext dbContext, IUserContext userContext) : IPersonQueryRepository
{
   private readonly ContactsDbContext _dbContext = dbContext;
   private readonly IUserContext _userContext = userContext;

   public async Task<PersonDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      await _dbContext.People
         .AsNoTracking()
         .Where(x => x.Id == id)
         .Select(x => x.ToPersonDto(x.Addresses.SingleOrDefault()))
         .FirstOrDefaultAsync(cancellationToken);

   public async Task<PagedResultDto<PersonLiteDto>> GetAsync(
      PersonSearchRequest request,
      CancellationToken cancellationToken = default)
   {
      var query = _dbContext.People.AsNoTracking();

      query = query.Where(x => x.OrganizationId == _userContext.OrganizationId);

      if (request.Type.HasValue)
      {
         query = query.Where(p => p.Type == request.Type);
      }

      if (!string.IsNullOrWhiteSpace(request.Name))
      {
         query = query.Where(p => EF.Functions.ILike(p.Name, $"%{request.Name}%"));
      }

      if (!string.IsNullOrWhiteSpace(request.Email))
      {
         query = query.Where(p => EF.Functions.ILike(p.Email, $"{request.Email}%"));
      }

      if (request.DocumentType.HasValue)
      {
         query = query.Where(p => p.DocumentType == request.DocumentType);
      }

      if (!string.IsNullOrWhiteSpace(request.DocumentNumber))
      {
         query = query.Where(u => EF.Functions.ILike(u.DocumentNumber, $"%{request.DocumentNumber}%"));
      }

      var pageNumber = request.PageNumber < 1 ? SharedConst.Pagination.DefaultPageNumber : request.PageNumber;
      var pageSize = request.PageSize < 1 ? SharedConst.Pagination.DefaultPageSize : Math.Min(request.PageSize, SharedConst.Pagination.MaxPageSize);
      var totalCount = await query.LongCountAsync(cancellationToken);

      var items = await query
         .OrderBy(x => x.Name)
         .Skip((pageNumber - 1) * pageSize)
         .Take(pageSize)
         .Select(x => x.ToPersonLiteDto())
         .ToListAsync(cancellationToken);

      var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

      return new PagedResultDto<PersonLiteDto>(items, pageNumber, pageSize, totalCount, totalPages);
   }

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      _dbContext.People
         .AsNoTracking()
         .AnyAsync(x => x.Id == id && 
                   x.OrganizationId == _userContext.OrganizationId, cancellationToken);

   public Task<bool> IsDocumentNumberUsedAsync(Guid id, DocumentType documentType, string documentNumber, CancellationToken cancellationToken = default) =>
      _dbContext.People
         .AsNoTracking()
         .AnyAsync(x => x.Id != id && 
                   x.DocumentType == documentType && 
                   x.DocumentNumber == documentNumber && 
                   x.OrganizationId == _userContext.OrganizationId, cancellationToken);
}

using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using IAM.Domain.QueryRepositories;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.DTOs.Responses;
using Shared.Infrastructure.QueryRepositories;

namespace IAM.Infrastructure.QueryRepositories;

public class OrganizationQueryRepository(IamDbContext dbContext) : IOrganizationQueryRepository
{
   private readonly IamDbContext _dbContext = dbContext;

   public async Task<OrganizationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
   {
      return await _dbContext.Organizations
          .AsNoTracking()
          .Where(c => c.Id == id)
          .Select(c => new OrganizationDto(c.Id, c.Code, c.Name, c.Description, c.DefaultLanguage, c.IsActive, c.CountryLkpId))
          .SingleOrDefaultAsync(cancellationToken);
   }

   public async Task<PagedResultDto<OrganizationDto>> GetAsync(OrganizationSearchRequest request, CancellationToken cancellationToken = default)
   {
      var query = _dbContext.Organizations.AsNoTracking();

      if (request.OrganizationId.HasValue)
      {
         query = query.Where(org => org.Id == request.OrganizationId.Value);
      }

      if (!string.IsNullOrWhiteSpace(request.Code))
      {
         var pattern = SearchPattern.Contains(request.Code);
         query = query.Where(org => EF.Functions.ILike(org.Code, pattern, SearchPattern.EscapeCharacter));
      }

      if (!string.IsNullOrWhiteSpace(request.Name))
      {
         var pattern = SearchPattern.Contains(request.Name);
         query = query.Where(org => EF.Functions.ILike(org.Name, pattern, SearchPattern.EscapeCharacter));
      }

      if (request.IsActive.HasValue)
      {
         query = query.Where(org => org.IsActive == request.IsActive.Value);
      }

      if (request.CountryLkpId.HasValue)
      {
         query = query.Where(org => org.CountryLkpId == request.CountryLkpId.Value);
      }

      return await query
         .OrderBy(org => org.Name)
         .ThenBy(org => org.Id)
         .Select(org => new OrganizationDto(org.Id, org.Code, org.Name, org.Description, org.DefaultLanguage, org.IsActive, org.CountryLkpId))
         .ToPagedResultAsync(request.PageNumber, request.PageSize, cancellationToken);
   }

   public async Task<IEnumerable<OrganizationLookupDto>> GetLookupAsync(OrganizationLookupRequest request, CancellationToken cancellationToken = default)
   {
      var query = _dbContext.Organizations.AsNoTracking();

      if (request.Id.HasValue)
      {
         query = query.Where(org => org.Id == request.Id.Value);
      }

      if (!string.IsNullOrWhiteSpace(request.Search))
      {
         var pattern = SearchPattern.Contains(request.Search);
         query = query.Where(org => EF.Functions.ILike(org.Code, pattern, SearchPattern.EscapeCharacter) ||
                                    EF.Functions.ILike(org.Name, pattern, SearchPattern.EscapeCharacter));
      }

      if (!request.IncludeInactive)
      {
         query = query.Where(org => org.IsActive);
      }

      return await query
         .OrderBy(org => org.Name)
         .Take(request.Take)
         .Select(org => new OrganizationLookupDto(org.Id, org.Code, org.Name, org.IsActive))
         .ToListAsync(cancellationToken);
   }

   public async Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
   {
      return await _dbContext.Organizations.AnyAsync(c => c.Code == code, cancellationToken);
   }
}

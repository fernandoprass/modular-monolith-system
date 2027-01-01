using Contacts.Domain.DTOs.Responses;
using Contacts.Domain.Mappers;
using Contacts.Domain.QueryRepositories;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;

namespace Contacts.Infrastructure.QueryRepositories;

public sealed class AddressQueryRepository(ContactsDbContext dbContext, IUserContext userContext) : IAddressQueryRepository
{
   private readonly ContactsDbContext _dbContext = dbContext;
   private readonly IUserContext _userContext = userContext;

   public async Task<AddressDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      await _dbContext.Addresses
         .AsNoTracking()
         .Where(x => x.Id == id && x.Person.OrganizationId == _userContext.OrganizationId)
         .Select(x => x.ToAddressDto())
         .FirstOrDefaultAsync(cancellationToken);

   public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
      _dbContext.Addresses
         .AsNoTracking()
         .AnyAsync(x => x.Id == id && x.Person.OrganizationId == _userContext.OrganizationId, cancellationToken);
}

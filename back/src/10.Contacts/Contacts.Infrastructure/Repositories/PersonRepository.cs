using Contacts.Domain.Entities;
using Contacts.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Repositories;

namespace Contacts.Infrastructure.Repositories;

public sealed class PersonRepository(ContactsDbContext dbContext)
   : BaseRepository<Person>(dbContext), IPersonRepository
{
   public override Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      _dbSet.Include(x => x.Addresses).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
}

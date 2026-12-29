using Contacts.Domain.Entities;
using Contacts.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Infrastructure.Repositories;

namespace Contacts.Infrastructure.Repositories;

public sealed class PersonRepository(ContactsDbContext dbContext)
   : BaseRepository<Person>(dbContext), IPersonRepository
{
   public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
      _dbSet.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

   public async Task CreateAsync(Person entity, CancellationToken cancellationToken = default) =>
      await _dbSet.AddAsync(entity, cancellationToken);

   public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
   {
      var entity = await GetByIdAsync(id, cancellationToken);
      if (entity is not null)
      {
         _dbSet.Remove(entity);
      }
   }
}

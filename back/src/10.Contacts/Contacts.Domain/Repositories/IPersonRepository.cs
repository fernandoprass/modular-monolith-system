using Contacts.Domain.Entities;
using Shared.Domain.Interfaces;

namespace Contacts.Domain.Repositories;

public interface IPersonRepository
{
   Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

   Task AddAsync(Person person, CancellationToken cancellationToken = default);
   void Update(Person person);
   Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

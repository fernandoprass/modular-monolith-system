using CRM.Domain.Entities;

namespace CRM.Domain.Repositories;

public interface IPersonRepository
{
   Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
   Task CreateAsync(Person entity, CancellationToken cancellationToken = default);
   Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

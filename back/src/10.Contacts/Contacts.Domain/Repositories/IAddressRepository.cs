using Shared.Domain.Interfaces;
using Contacts.Domain.Entities;

namespace Contacts.Domain.Repositories;

public interface IAddressRepository : IBaseRepository<Address, Guid>
{
}

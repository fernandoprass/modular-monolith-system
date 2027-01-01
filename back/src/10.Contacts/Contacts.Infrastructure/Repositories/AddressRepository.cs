using Contacts.Domain.Entities;
using Contacts.Domain.Repositories;
using Shared.Infrastructure.Repositories;

namespace Contacts.Infrastructure.Repositories;

public sealed class AddressRepository(ContactsDbContext dbContext)
   : BaseRepository<Address>(dbContext), IAddressRepository
{
}

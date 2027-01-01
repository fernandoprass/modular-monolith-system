using Contacts.Domain.Repositories;
using Shared.Domain.Interfaces;

namespace Contacts.Domain.Interfaces;

public interface IContactsUnitOfWork : IUnitOfWork
{
   Contacts.Domain.Repositories.IAddressRepository Addresses { get; }
   IPersonRepository People { get; }
}

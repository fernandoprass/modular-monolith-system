using Contacts.Domain.Repositories;
using Shared.Domain.Interfaces;

namespace Contacts.Domain.Interfaces;

public interface IContactsUnitOfWork : IUnitOfWork
{
   IPersonRepository People { get; }
}

using Contacts.Domain.Interfaces;
using Contacts.Domain.Repositories;
using Contacts.Infrastructure.Repositories;
using Shared.Application.Contracts;
using Shared.Infrastructure.UoW;

namespace Contacts.Infrastructure.UoW;

internal sealed class ContactsUnitOfWork(ContactsDbContext dbContext, IUserContext userContext)
   : UnitOfWork<ContactsDbContext>(dbContext, userContext), IContactsUnitOfWork
{
   private readonly ContactsDbContext _dbContext = dbContext;
   public IAddressRepository Addresses { get; } = new AddressRepository(dbContext);
   public IPersonRepository People => new PersonRepository(_dbContext);

}

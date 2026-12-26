using CRM.Domain.Interfaces;
using CRM.Domain.Repositories;
using CRM.Infrastructure.Repositories;
using Shared.Application.Contracts;
using Shared.Infrastructure.UoW;

namespace CRM.Infrastructure.UoW;

internal sealed class CrmUnitOfWork(CrmDbContext dbContext, IUserContext userContext)
   : UnitOfWork<CrmDbContext>(dbContext, userContext), ICrmUnitOfWork
{
   private readonly CrmDbContext _dbContext = dbContext;

   public IPersonRepository People => new PersonRepository(_dbContext);
}

using CRM.Domain.Interfaces;
using Shared.Application.Contracts;
using Shared.Infrastructure.UoW;

namespace CRM.Infrastructure.UoW;

internal sealed class CrmUnitOfWork(CrmDbContext dbContext, IUserContext userContext)
   : UnitOfWork<CrmDbContext>(dbContext, userContext), ICrmUnitOfWork
{
}

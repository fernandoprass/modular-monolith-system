using CRM.Domain.Repositories;
using Shared.Domain.Interfaces;

namespace CRM.Domain.Interfaces;

public interface ICrmUnitOfWork : IUnitOfWork
{
   IPersonRepository People { get; }
}

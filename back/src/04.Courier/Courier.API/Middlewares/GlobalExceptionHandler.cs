using Courier.Domain;
using Shared.Infrastructure.ExceptionHandling;

namespace Courier.API.Middlewares;

// The module generator copies this adapter until it registers shared startup directly.
public sealed class GlobalExceptionHandler(
   ILogger<GlobalExceptionHandler> logger,
   IServiceScopeFactory scopeFactory)
   : SharedGlobalExceptionHandler(CourierConst.System.ModuleName, logger, scopeFactory)
{
}

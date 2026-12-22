using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sentinel.Application.Contracts;
using Sentinel.Domain;
using Sentinel.Domain.DTOs.Requests;
using Shared.Application.Contracts;
using Shared.Domain.Messages;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;

namespace Sentinel.API.Controllers;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/sentinel/logs")]
[Authorize]
public class LogController(ISentinelLogService sentinelLogService, IUserContext userContext) : BaseController(userContext)
{
   private readonly ISentinelLogService _sentinelLogService = sentinelLogService;

   [HttpGet("audit")]
   [Authorize]
   [RequirePermission(SentinelPermission.AuditLogs.Read)]
   public async Task<IActionResult> GetAuditLogsByParams([FromQuery] AuditLogSearchRequest request, CancellationToken cancellationToken)
   {
      var result = await _sentinelLogService.GetAuditLogsByParamsAsync(request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpGet("audit/{id:guid}")]
   [Authorize]
   [RequirePermission(SentinelPermission.AuditLogs.Read)]
   public async Task<IActionResult> GetAuditLogById(Guid id, CancellationToken cancellationToken)
   {
      var result = await _sentinelLogService.GetAuditLogByIdAsync(id, cancellationToken);
      return result.HasError ? NotFound(Translate(result)) : OkOrNotFound(result);
   }

   [HttpGet("system")]
   [Authorize]
   [RequirePermission(SentinelPermission.SystemLogs.Read)]
   public async Task<IActionResult> GetSystemLogsByParams([FromQuery] SystemLogSearchRequest request, CancellationToken cancellationToken)
   {
      var result = await _sentinelLogService.GetSystemLogsByParamsAsync(request, cancellationToken);
      if (result.Messages.Any(message => message is UnauthorizedAccessError))
      {
         return Forbid();
      }

      return OkOrNotFound(result);
   }

   [HttpGet("system/{id:guid}")]
   [Authorize]
   [RequirePermission(SentinelPermission.SystemLogs.Read)]
   public async Task<IActionResult> GetSystemLogById(Guid id, CancellationToken cancellationToken)
   {
      var result = await _sentinelLogService.GetSystemLogByIdAsync(id, cancellationToken);
      if (result.Messages.Any(message => message is UnauthorizedAccessError))
      {
         return Forbid();
      }

      return result.HasError ? NotFound(Translate(result)) : OkOrNotFound(result);
   }
}

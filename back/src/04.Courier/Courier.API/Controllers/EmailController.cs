using Asp.Versioning;
using Courier.Application.Contracts;
using Courier.Domain;
using Courier.Domain.DTOs.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;

namespace Courier.API.Controllers;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/emails")]
[Authorize]
public class EmailController(IEmailService emailService, IUserContext userContext) : BaseController(userContext)
{
   private readonly IEmailService _emailService = emailService;

   [HttpGet("")]
   [Authorize]
   [RequirePermission(CourierPermission.Emails.Read)]
   public async Task<IActionResult> GetByParams([FromQuery] EmailSearchRequest request, CancellationToken cancellationToken)
   {
      var result = await _emailService.GetAsync(request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpGet("{id:guid}")]
   [Authorize]
   [RequirePermission(CourierPermission.Emails.Read)]
   public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
   {
      var result = await _emailService.GetByIdAsync(id, cancellationToken);
      return result.HasError ? NotFound(Translate(result)) : OkOrNotFound(result);
   }

   [HttpPost("")]
   [Authorize]
   [RequirePermission(CourierPermission.Emails.Write)]
   public async Task<IActionResult> Create([FromBody] EmailCreateRequest request, CancellationToken cancellationToken)
   {
      var result = await _emailService.CreateAsync(request, cancellationToken);
      return result.HasError ? OkOrNotFound(result) : Created(string.Empty, Translate(result));
   }
}

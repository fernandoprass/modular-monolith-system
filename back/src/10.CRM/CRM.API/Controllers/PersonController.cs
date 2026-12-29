using CRM.Application.Contracts;
using CRM.Domain.DTOs.Requests;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;
using CRM.Domain;

namespace CRM.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/crm/people")]
[Authorize]
public sealed class PersonController(
   IPersonService service,
   IUserContext userContext) : BaseController(userContext)
{
   private readonly IPersonService _service = service;

   [HttpGet("{id:guid}")]
   [RequirePermission(CrmPermission.People.Read)]
   public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
      OkOrNotFound(await _service.GetByIdAsync(id, cancellationToken));

   [HttpGet]
   [RequirePermission(CrmPermission.People.Read)]
   public async Task<IActionResult> Get([FromQuery] PersonSearchRequest request,
      CancellationToken cancellationToken) =>
      Ok(await _service.GetAsync(request, cancellationToken));

   [HttpGet("{id:guid}/exists")]
   [RequirePermission(CrmPermission.People.Read)]
   public async Task<IActionResult> Exists(Guid id, CancellationToken cancellationToken) =>
      Ok(await _service.ExistsAsync(id, cancellationToken));

   [HttpPost]
   [RequirePermission(CrmPermission.People.Write)]
   public async Task<IActionResult> Create([FromBody] PersonCreateRequest request, CancellationToken cancellationToken)
   {
      var result = await _service.CreateAsync(request, cancellationToken);
      return result.HasError ? OkOrNotFound(result) : Created(string.Empty, Translate(result));
   }

   [HttpPut("{id:guid}")]
   [RequirePermission(CrmPermission.People.Write)]
   public async Task<IActionResult> Update(
      Guid id,
      [FromBody] PersonUpdateRequest request,
      CancellationToken cancellationToken) =>
      OkOrNotFound(await _service.UpdateAsync(id, request, cancellationToken));

   [HttpDelete("{id:guid}")]
   [RequirePermission(CrmPermission.People.Write)]
   public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
      OkOrNotFound(await _service.DeleteAsync(id, cancellationToken));
}

using Contacts.Application.Contracts;
using Contacts.Domain.DTOs.Requests;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;
using Contacts.Domain;

namespace Contacts.API.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/contacts/people")]
[Authorize]
public sealed class PersonController(
   IPersonService service,
   IPersonOrchestrator orchestrator,
   IUserContext userContext) : BaseController(userContext)
{
   private readonly IPersonService _service = service;

   [HttpGet("{id:guid}")]
   [RequirePermission(ContactsPermission.People.Read)]
   public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken) =>
      OkOrNotFound(await _service.GetByIdAsync(id, cancellationToken));

   [HttpGet]
   [RequirePermission(ContactsPermission.People.Read)]
   public async Task<IActionResult> Get([FromQuery] PersonSearchRequest request,
      CancellationToken cancellationToken) =>
      Ok(await _service.GetAsync(request, cancellationToken));

   [HttpGet("{id:guid}/exists")]
   [RequirePermission(ContactsPermission.People.Read)]
   public async Task<IActionResult> Exists(Guid id, CancellationToken cancellationToken) =>
      Ok(await _service.ExistsAsync(id, cancellationToken));

   [HttpPost]
   [RequirePermission(ContactsPermission.People.Write)]
   public async Task<IActionResult> Create([FromBody] PersonCreateRequest request, CancellationToken cancellationToken)
   {
      var result = await orchestrator.CreateAsync(request, cancellationToken);
      return result.HasError ? OkOrNotFound(result) : Created(string.Empty, Translate(result));
   }

   [HttpPut("{id:guid}")]
   [RequirePermission(ContactsPermission.People.Write)]
   public async Task<IActionResult> Update(
      Guid id,
      [FromBody] PersonUpdateRequest request,
      CancellationToken cancellationToken) =>
      OkOrNotFound(await orchestrator.UpdateAsync(id, request, cancellationToken));

   [HttpDelete("{id:guid}")]
   [RequirePermission(ContactsPermission.People.Write)]
   public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
      OkOrNotFound(await orchestrator.DeleteAsync(id, cancellationToken));

   [HttpGet("document-types")]
   [RequirePermission(ContactsPermission.People.Read)]
   public IActionResult GetDocumentTypes() => Ok(_service.GetDocumentTypes());
}

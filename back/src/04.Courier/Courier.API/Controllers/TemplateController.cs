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
[Route("api/v{version:apiVersion}/templates")]
[Authorize]
public class TemplateController(ITemplateService templateService, IUserContext userContext) : BaseController(userContext)
{
   private readonly ITemplateService _templateService = templateService;

   [HttpGet("")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Read)]
   public async Task<IActionResult> GetByParams([FromQuery] TemplateSearchRequest request, CancellationToken cancellationToken)
   {
      var result = await _templateService.GetAsync(request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpGet("{id:guid}")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Read)]
   public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
   {
      var result = await _templateService.GetByIdAsync(id, cancellationToken);
      return result.HasError ? NotFound(Translate(result)) : OkOrNotFound(result);
   }

   [HttpPost("")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> Create([FromBody] TemplateCreateRequest request, CancellationToken cancellationToken)
   {
      var result = await _templateService.CreateAsync(request, cancellationToken);
      return result.HasError ? OkOrNotFound(result) : Created(string.Empty, Translate(result));
   }

   [HttpPut("{id:guid}")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> Update(Guid id, [FromBody] TemplateUpdateRequest request, CancellationToken cancellationToken)
   {
      var result = await _templateService.UpdateAsync(id, request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpDelete("{id:guid}")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
   {
      var result = await _templateService.DeleteAsync(id, cancellationToken);
      return result.HasError ? NotFound(Translate(result)) : OkOrNotFound(result);
   }

   [HttpPost("{id:guid}/translations")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> AddTranslation(Guid id, [FromBody] TemplateTranslationRequest request, CancellationToken cancellationToken)
   {
      var result = await _templateService.AddTranslationAsync(id, request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpPut("{id:guid}/translations/{language}")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> UpdateTranslation(Guid id, string language, [FromBody] TemplateTranslationRequest request, CancellationToken cancellationToken)
   {
      var result = await _templateService.UpdateTranslationAsync(id, language, request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpDelete("{id:guid}/translations/{language}")]
   [Authorize]
   [RequirePermission(CourierPermission.Templates.Write)]
   public async Task<IActionResult> RemoveTranslation(Guid id, string language, CancellationToken cancellationToken)
   {
      var result = await _templateService.RemoveTranslationAsync(id, language, cancellationToken);
      return OkOrNotFound(result);
   }
}

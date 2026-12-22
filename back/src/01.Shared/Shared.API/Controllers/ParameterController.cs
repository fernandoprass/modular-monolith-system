using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.Enums;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;

namespace Shared.API.Controllers;

[Authorize]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/shared/parameters")]
public class ParameterController(
   IParameterService parameterService,
   IUserContext userContext) : BaseController(userContext)
{
   private readonly IParameterService _parameterService = parameterService;

   [HttpGet("{id:guid}")]
   [RequirePermission(SharedPermission.Parameters.Read)]
   public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
   {
      var parameter = await _parameterService.GetByIdAsync(id, cancellationToken);
      return OkOrNotFound(parameter);
   }

   [HttpGet]
   [RequirePermission(SharedPermission.Parameters.Read)]
   public async Task<IActionResult> GetByParams([FromQuery] ParameterSearchRequest request, CancellationToken cancellationToken = default)
   {
      var parameters = await _parameterService.GetAsync(request, cancellationToken);
      return OkOrNotFound(parameters);
   }

   [HttpGet("my-organization")]
   [RequirePermission(SharedPermission.Parameters.MyOrganization)]
   public async Task<IActionResult> GetOrganizationParameters(CancellationToken cancellationToken = default)
   {
      var parameters = await _parameterService.GetOwnerIdAsync(ParameterOverrideType.Organization, cancellationToken);
      return OkOrNotFound(parameters);
   }

   [HttpGet("me")]
   [RequirePermission(SharedPermission.Parameters.Me)]
   public async Task<IActionResult> GetUserParameters(ParameterOverrideType overrideType, CancellationToken cancellationToken = default)
   {
      var parameters = await _parameterService.GetOwnerIdAsync(ParameterOverrideType.User, cancellationToken);
      return OkOrNotFound(parameters);
   }

   [HttpGet("value")]
   [RequirePermission(SharedPermission.Parameters.Read)]
   public async Task<IActionResult> GetValue([FromQuery] string key, CancellationToken cancellationToken = default)
   {
      var parameter = await _parameterService.GetValueAsync(key, cancellationToken);
      return OkOrNotFound(parameter);
   }

   [HttpPut("{id:guid}")]
   [RequirePermission(SharedPermission.Parameters.Write)]
   public async Task<IActionResult> Update(Guid id, [FromBody] ParameterUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var response = await _parameterService.UpdateAsync(id, request, cancellationToken);

      return OkOrNotFound(response);
   }

   [HttpPut("{id:guid}/override")]
   [RequirePermission(SharedPermission.Parameters.Override)]
   public async Task<IActionResult> SaveOverride(Guid id, ParameterOwnerUpdateRequest request, CancellationToken cancellationToken = default)
   {
      var result = await _parameterService.SaveOverrideValueAsync(id, request, cancellationToken);
      return OkOrNotFound(result);
   }

   [HttpDelete("{id:guid}/override")]
   [RequirePermission(SharedPermission.Parameters.Override)]
   public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
   {
      var result = await _parameterService.DeleteOverrideValueAsync(id, cancellationToken);
      return OkOrNotFound(result);
   }
}


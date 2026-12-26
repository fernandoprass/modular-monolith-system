using Asp.Versioning;
using CRM.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Infrastructure.Controllers;

namespace CRM.API.Controllers;

[ApiVersion(1)]
[Route("api/v{version:apiVersion}/" + CrmConst.System.Route + "/health")]
public sealed class CrmHealthController(IUserContext userContext) : BaseController(userContext)
{
   [AllowAnonymous]
   [HttpGet]
   public IActionResult Get() => Ok(new { Status = "Ok", Module = CrmConst.System.ModuleName });
}

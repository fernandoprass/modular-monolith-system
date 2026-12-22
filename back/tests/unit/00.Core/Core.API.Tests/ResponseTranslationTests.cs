using Courier.API.Controllers;
using Courier.Application.Contracts;
using Courier.Domain;
using Courier.Domain.DTOs.Requests;
using Courier.Domain.DTOs.Responses;
using Courier.Domain.Enums;
using Courier.Domain.Messages;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Myce.Response;
using NSubstitute;
using Sentinel.API.Controllers;
using Sentinel.Application.Contracts;
using Sentinel.Domain.DTOs.Responses;
using Shared.API.Controllers;
using Shared.Application.Contracts;
using Shared.Domain;
using Shared.Domain.DTOs.Requests;
using Shared.Domain.Enums;
using Shared.Domain.Messages;
using Shared.Infrastructure.Security;
using System.Security.Claims;
using System.Text.Json;

namespace Core.API.Tests;

public class ResponseTranslationTests
{
   private static CancellationToken Token => TestContext.Current.CancellationToken;
   private static readonly CourierTranslatedMessagesProvider CourierMessages = CourierTranslatedMessagesProvider.Instance;
   private static readonly SharedTranslatedMessagesProvider SharedMessages = SharedTranslatedMessagesProvider.Instance;

   public static TheoryData<string> Languages => new(LanguageOptions.AllowedLanguages);

   [Theory]
   [MemberData(nameof(Languages))]
   public async Task LookupUpdateTranslatesStaleRevisionAsConflictAndOtherErrorsAsBadRequest(string language)
   {
      var service = Substitute.For<ILookupService>();
      var id = Guid.NewGuid();
      var request = new LookupUpdateRequest(null, true, []);
      service.UpdateAsync(id, request, Token).Returns(
         Result.Failure(SharedMessages.Error(SharedTranslatedMessagesProvider.LookupConcurrencyError)),
         Result.Failure(new NotFoundError()));
      var controller = new LookupController(service, Context(language));

      Body(await controller.Update(id, request, Token), 409, language, SharedTranslatedMessagesProvider.LookupConcurrencyError);
      Body(await controller.Update(id, request, Token), 400, language, SharedTranslatedMessagesProvider.NotFoundError);
   }

   [Theory]
   [MemberData(nameof(Languages))]
   public async Task CourierCreateTranslatesSuccessAndPreservesData(string language)
   {
      var service = Substitute.For<ITemplateService>();
      var request = new TemplateCreateRequest("iam", "welcome", false, NotificationSeverity.Information, RetentionPolicy.Standard);
      var dto = new TemplateDto(Guid.NewGuid(), request.Module, request.Key, false, request.Severity,
         request.RetentionPolicy, DateTime.UtcNow, Guid.NewGuid(), null, null, []);
      service.CreateAsync(request, Token).Returns(new Result<TemplateDto>(dto,
         [CourierMessages.CreatedSuccess(CourierConst.Message.Variable.Template)]));
      var controller = new TemplateController(service, Context(language));

      var response = await controller.Create(request, Token);

      var body = Body(response, 201, language, SharedTranslatedMessagesProvider.CrudCreatedSuccessInfo);
      body.GetProperty("data").GetProperty("id").GetGuid().Should().Be(dto.Id);
   }

   [Theory]
   [MemberData(nameof(Languages))]
   public async Task CourierDeleteUsesHeaderBeforeClaimForSuccessfulResult(string language)
   {
      var service = Substitute.For<ITemplateService>();
      var id = Guid.NewGuid();
      service.DeleteAsync(id, Token).Returns(Result.Success(
         CourierMessages.DeletedSuccess(CourierConst.Message.Variable.Template)));
      var claim = LanguageOptions.AllowedLanguages.First(x => x != language);
      var controller = new TemplateController(service, Context(language, claim));

      Body(await controller.Delete(id, Token), 200, language, SharedTranslatedMessagesProvider.CrudDeletedSuccessInfo);
   }

   [Theory]
   [MemberData(nameof(Languages))]
   public async Task CourierTranslatesDetailedErrorsAndModuleValidation(string language)
   {
      var service = Substitute.For<ITemplateService>();
      var id = Guid.NewGuid();
      service.DeleteAsync(id, Token).Returns(Result.Failure(CourierMessages.NotFound(CourierConst.Message.Variable.Template)));
      var request = new TemplateCreateRequest("iam", "welcome", false, NotificationSeverity.Information, RetentionPolicy.Standard);
      service.CreateAsync(request, Token).Returns(Result<TemplateDto>.Failure(new TemplateChannelRequiredError()));
      var controller = new TemplateController(service, Context(language));

      Body(await controller.Delete(id, Token), 404, language, SharedTranslatedMessagesProvider.NotFoundDetailedError);
      Body(await controller.Create(request, Token), 400, language,
         CourierTranslatedMessagesProvider.TemplateChannelRequiredError, CourierMessages);
   }

   [Theory]
   [MemberData(nameof(Languages))]
   public async Task SentinelTranslatesMissingLogsAndPreservesForbid(string language)
   {
      var service = Substitute.For<ISentinelLogService>();
      var id = Guid.NewGuid();
      service.GetAuditLogByIdAsync(id, Token).Returns(Result<AuditLogDto>.Failure(new NotFoundError()));
      service.GetSystemLogByIdAsync(id, Token).Returns(Result<SystemLogDto>.Failure(new UnauthorizedAccessError()));
      var controller = new LogController(service, Context(language));

      Body(await controller.GetAuditLogById(id, Token), 404, language, SharedTranslatedMessagesProvider.NotFoundError);
      (await controller.GetSystemLogById(id, Token)).Should().BeOfType<ForbidResult>();
   }

   [Fact]
   public async Task UnsupportedHeaderFallsBackToClaimThenDefault()
   {
      var service = Substitute.For<ISentinelLogService>();
      var id = Guid.NewGuid();
      service.GetAuditLogByIdAsync(id, Token).Returns(_ => Result<AuditLogDto>.Failure(new NotFoundError()));
      var claim = LanguageOptions.AllowedLanguages.First(x => x != SharedConst.System.DefaultLanguage);
      var withClaim = new LogController(service, Context("*", claim));
      var withoutClaim = new LogController(service, Context("*"));

      Body(await withClaim.GetAuditLogById(id, Token), 404, claim, SharedTranslatedMessagesProvider.NotFoundError);
      Body(await withoutClaim.GetAuditLogById(id, Token), 404, SharedConst.System.DefaultLanguage, SharedTranslatedMessagesProvider.NotFoundError);
   }

   private static AspNetUserContext Context(string header, string? claim = null)
   {
      var http = new DefaultHttpContext();
      http.Request.Headers.AcceptLanguage = header;
      if (claim != null)
         http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SharedConst.Security.Claim.Language, claim)]));
      var accessor = Substitute.For<IHttpContextAccessor>();
      accessor.HttpContext.Returns(http);
      return new AspNetUserContext(accessor);
   }

   private static JsonElement Body(IActionResult response, int status, string language, string code,
      BaseTranslatedMessagesProvider? provider = null)
   {
      var result = response.Should().BeAssignableTo<ObjectResult>().Subject;
      result.StatusCode.Should().Be(status);
      var body = JsonSerializer.SerializeToElement(result.Value, JsonSerializerOptions.Web);
      var message = body.GetProperty("messages")[0];
      var template = (provider ?? SharedMessages).GetTranslations(code)[language];
      message.GetProperty("language").GetString().Should().Be(language);
      message.GetProperty("code").GetString().Should().Be(code);
      message.GetProperty("text").GetString().Should().Be(template);

      var expectedTitle = template;
      if (template.Contains("{entity}"))
      {
         var entity = CourierMessages.GetVariableTranslations(CourierConst.Message.Variable.Template)[language];
         var variable = message.GetProperty("variables").EnumerateArray().Should().ContainSingle().Which;
         variable.GetProperty("name").GetString().Should().Be(SharedConst.Message.Variable.Entity);
         variable.GetProperty("value").GetString().Should().Be(entity);
         expectedTitle = template.Replace("{entity}", entity);
      }

      body.GetProperty("title").GetString().Should().Be(expectedTitle);
      return body;
   }
}

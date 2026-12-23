using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Shared.Application.Contracts;
using NSubstitute;
using Shared.Infrastructure.Authorization;
using System.Net;
using System.Security.Claims;

namespace Shared.Infrastructure.Tests.Authorization;

public class IamPermissionClientTests
{
   [Theory]
   [InlineData(null, "test-key")]
   [InlineData("ftp://iam/", "test-key")]
   [InlineData("https://iam/", " ")]
   [InlineData("https://user@iam/", "test-key")]
   public void RemoteRegistration_RejectsInvalidSettings(string? url, string key)
   {
      var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
      {
         ["Iam:BaseUrl"] = url,
         ["Iam:InternalApiKey"] = key
      }).Build();

      var act = () => new ServiceCollection().AddRemotePermissionEvaluator(configuration);

      act.Should().Throw<InvalidOperationException>();
   }

   [Fact]
   public void SharedRegistration_RegistersOneHandlerWithoutChoosingAnEvaluator()
   {
      var services = new ServiceCollection().AddSharedAuthorization().AddSharedAuthorization();
      services.Should().ContainSingle(item => item.ServiceType == typeof(IAuthorizationHandler));
      services.Should().NotContain(item => item.ServiceType == typeof(IPermissionEvaluator));
   }

   [Theory]
   [InlineData(HttpStatusCode.RequestTimeout, "")]
   [InlineData(HttpStatusCode.ServiceUnavailable, "{\"allowed\":true}")]
   [InlineData(HttpStatusCode.Unauthorized, "{\"allowed\":true}")]
   [InlineData(HttpStatusCode.OK, "invalid")]
   [InlineData(HttpStatusCode.OK, "{}")]
   public async Task HasPermissionAsync_DeniesUntrustedResponses(HttpStatusCode status, string body)
   {
      var http = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("Bearer")) };
      http.Request.Headers.Authorization = "Bearer test-token";
      var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
      {
         ["Iam:BaseUrl"] = "https://iam/",
         ["Iam:InternalApiKey"] = "test-key"
      }).Build();
      var factory = Substitute.For<IHttpClientFactory>();
      var handler = new ResponseHandler(status, body);
      factory.CreateClient(IamPermissionClient.ClientName).Returns(new HttpClient(handler));
      var client = new IamPermissionClient(new HttpContextAccessor { HttpContext = http }, factory, configuration,
         NullLogger<IamPermissionClient>.Instance);

      var allowed = await client.HasPermissionAsync("iam.users.read", TestContext.Current.CancellationToken);

      allowed.Should().BeFalse();
      handler.Calls.Should().Be(1);
   }

   private sealed class ResponseHandler(HttpStatusCode status, string body) : HttpMessageHandler
   {
      public int Calls { get; private set; }

      protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
      {
         Calls++;
         if (status == HttpStatusCode.RequestTimeout)
            throw new TaskCanceledException("IAM timed out");
         return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
      }
   }
}

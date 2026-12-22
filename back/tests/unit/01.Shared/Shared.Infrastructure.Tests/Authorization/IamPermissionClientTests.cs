using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shared.Infrastructure.Authorization;
using System.Net;
using System.Security.Claims;

namespace Shared.Infrastructure.Tests.Authorization;

public class IamPermissionClientTests
{
   [Theory]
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
         return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
      }
   }
}

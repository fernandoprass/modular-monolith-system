using Microsoft.AspNetCore.Http;
using NSubstitute;
using Shared.Infrastructure.ExceptionHandling;

namespace Shared.Infrastructure.Tests.ExceptionHandling;

public class ExceptionRequestFactoryTests
{
   [Fact]
   public void Create_ShouldOnlyRecordApprovedRequestMetadata()
   {
      var request = Substitute.For<HttpRequest>();
      request.Method = HttpMethods.Post;
      request.IsHttps = true;
      request.Host = new HostString("private.example");
      request.Path = "/api/private";
      request.QueryString = new QueryString("?private=secret");
      request.ContentType = "application/json; private=secret";
      request.ContentLength = 42;

      var properties = ExceptionRequestFactory.Create(request, StatusCodes.Status500InternalServerError);

      Assert.Equal(4, properties.Count);
      Assert.Equal(HttpMethods.Post, properties["method"]);
      Assert.Equal("https", properties["scheme"]);
      Assert.Equal(42L, properties["contentLength"]);
      Assert.Equal(StatusCodes.Status500InternalServerError, properties["statusCode"]);
   }

   [Fact]
   public void Create_ShouldNormalizeUnknownMethodsAndOmitMissingContentLength()
   {
      var request = Substitute.For<HttpRequest>();
      request.Method = "PRIVATE";

      var properties = ExceptionRequestFactory.Create(request);

      Assert.Equal("OTHER", properties["method"]);
      Assert.False(properties.ContainsKey("contentLength"));
   }
}

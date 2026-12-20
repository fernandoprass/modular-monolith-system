using Microsoft.AspNetCore.Http;

namespace Shared.Infrastructure.ExceptionHandling;

public static class ExceptionRequestFactory
{
   public static Dictionary<string, object> Create(HttpRequest httpRequest)
   {
      // Only record bounded metadata. Paths, headers and query keys may contain user data.
      var properties = new Dictionary<string, object>
      {
         ["method"] = httpRequest.Method switch
         {
            "GET" or "POST" or "PUT" or "PATCH" or "DELETE" or "OPTIONS" or "HEAD" => httpRequest.Method,
            _ => "OTHER"
         },
         ["scheme"] = httpRequest.IsHttps ? "https" : "http"
      };

      if (httpRequest.ContentLength.HasValue)
      {
         properties.Add("contentLength", httpRequest.ContentLength.Value);
      }

      return properties;
   }

   public static Dictionary<string, object> Create(HttpRequest httpRequest, int statusCode)
   {
      var properties = Create(httpRequest);
      properties.Add("statusCode", statusCode);

      return properties;
   }
}

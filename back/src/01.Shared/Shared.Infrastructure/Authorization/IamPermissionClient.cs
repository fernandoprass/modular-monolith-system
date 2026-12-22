using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shared.Infrastructure.Authorization;

internal sealed class IamPermissionClient(
   IHttpContextAccessor accessor,
   IHttpClientFactory clients,
   IConfiguration configuration,
   ILogger<IamPermissionClient> logger) : IPermissionEvaluator
{
   public const string ClientName = "IamAuthorization";

   public async Task<bool> HasPermissionAsync(string permission, CancellationToken cancellationToken = default)
   {
      cancellationToken.ThrowIfCancellationRequested();
      var http = accessor.HttpContext;
      var key = configuration["Iam:InternalApiKey"];
      if (http?.User.Identity?.IsAuthenticated != true || string.IsNullOrWhiteSpace(permission) ||
          !AuthenticationHeaderValue.TryParse(http.Request.Headers.Authorization, out var token) ||
          !token.Scheme.Equals("Bearer", StringComparison.OrdinalIgnoreCase) || string.IsNullOrWhiteSpace(token.Parameter))
         return false;

      if (string.IsNullOrWhiteSpace(key) || !Uri.TryCreate(configuration["Iam:BaseUrl"], UriKind.Absolute, out var baseUrl)
          || baseUrl.Scheme is not ("http" or "https"))
      {
         logger.LogError("IAM authorization is not configured");
         return false;
      }

      try
      {
         using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUrl, "api/v1/iam/authorization/check"));
         request.Headers.Authorization = token;
         request.Headers.Add("X-Internal-Api-Key", key);
         request.Content = JsonContent.Create(new { permission });
         using var client = clients.CreateClient(ClientName);
         using var response = await client.SendAsync(request, cancellationToken);
         response.EnsureSuccessStatusCode();
         return (await response.Content.ReadFromJsonAsync<Decision>(cancellationToken))?.Allowed == true;
      }
      catch (Exception ex) when (ex is HttpRequestException or JsonException or NotSupportedException or IOException
         || ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
      {
         logger.LogWarning("IAM permission check failed ({FailureType})", ex.GetType().Name);
         return false;
      }
   }

   private sealed record Decision(bool Allowed);
}

using IAM.Domain.DTOs.Requests;
using IAM.Domain.DTOs.Responses;
using System.Net.Http.Json;

namespace Core.API.EndToEnd.Tests.Infrastructure;

public sealed class CoreApiClient(HttpClient httpClient)
{
   private readonly HttpClient _httpClient = httpClient;

   public async Task<OrganizationDto> CreateOrganizationAsync(
      OrganizationCreateRequest request,
      CancellationToken cancellationToken = default)
   {
      var response = await _httpClient.PostAsJsonAsync("/api/v1/iam/organizations", request, cancellationToken);
      await response.EnsureSuccessStatusCodeAsync(cancellationToken);

      return await response.ReadResultDataAsync<OrganizationDto>(cancellationToken);
   }

   public async Task<AuthenticatedCoreApiClient> LoginAsync(
      string email,
      string password,
      CancellationToken cancellationToken = default)
   {
      using var response = await RequestLoginAsync(email, password, cancellationToken: cancellationToken);
      await response.EnsureSuccessStatusCodeAsync(cancellationToken);

      var login = await response.ReadResultDataAsync<LoginData>(cancellationToken);
      if (string.IsNullOrWhiteSpace(login.Token))
      {
         throw new InvalidOperationException("Login response did not contain a token.");
      }

      return new AuthenticatedCoreApiClient(_httpClient, login.Token);
   }

   internal async Task<HttpResponseMessage> RequestLoginAsync(
      string email, string password, string? language = null, CancellationToken cancellationToken = default)
   {
      using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/iam/authentication/login")
      {
         Content = JsonContent.Create(new UserLoginRequest(email, password))
      };
      if (language != null)
         request.Headers.AcceptLanguage.ParseAdd(language);
      return await _httpClient.SendAsync(request, cancellationToken);
   }
}

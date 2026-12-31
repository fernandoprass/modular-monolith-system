extern alias CoreApi;

using Asp.Versioning;
using Core.API.EndToEnd.Tests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Shared.Infrastructure.Authorization;
using Shared.Infrastructure.Controllers;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Core.API.EndToEnd.Tests.CrossModule;

public class ControllerConventionTests(CoreApiTestFixture core, ITestOutputHelper output)
{
   private const string Prefix = "api/v{version:apiVersion}/";

   // Scenario: Check Contacts health through Core
   // Given an anonymous client connected to Core
   // When it requests the versioned Contacts health route
   // Then Core returns HTTP 200
   // And the response identifies Contacts with status Ok
   [Fact]
   public async Task ContactsHealth_ShouldBeAvailableAnonymouslyThroughCore()
   {
      var ct = TestContext.Current.CancellationToken;
      using var client = core.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
      using var response = await client.GetAsync("/api/v1/contacts/health", ct);

      Assert.Equal(HttpStatusCode.OK, response.StatusCode);
      using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
      Assert.Equal("Contacts", body.RootElement.GetProperty("module").GetString());
      Assert.Equal("Ok", body.RootElement.GetProperty("status").GetString());
   }

   private IEnumerable<RouteEndpoint> ControllerRoutes() =>
      core.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
         .Where(endpoint => endpoint.Metadata.GetMetadata<ControllerActionDescriptor>() != null);

   // Scenario: Check controller conventions against the running Core host
   // Given the controllers registered by Core
   // When their routes, versions and authorization metadata are inspected
   // Then only health, login and registration are public
   // And protected business actions require a permission
   [Fact]
   public void Controllers_ShouldDeclareVersionedRoutesAndAccessPolicy()
   {
      var routes = ControllerRoutes().ToArray();
      Assert.NotEmpty(routes);
      foreach (var endpoint in routes)
      {
         var action = endpoint.Metadata.GetRequiredMetadata<ControllerActionDescriptor>();
         var controller = action.ControllerTypeInfo;
         var module = controller.Assembly.GetName().Name!.Split('.')[0].ToLowerInvariant();
         var route = endpoint.RoutePattern.RawText!.Trim('/');
         var method = Assert.Single(endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods);
         Assert.StartsWith(Prefix, route);
         Assert.NotEmpty(controller.GetCustomAttributes<ApiVersionAttribute>().SelectMany(attribute => attribute.Versions));
         var path = route[Prefix.Length..];
         var coreHealth = controller.AsType() == typeof(CoreApi::Core.API.Controllers.HealthController);
         if (!coreHealth)
         {
            Assert.True(typeof(BaseController).IsAssignableFrom(controller), action.DisplayName);
            if (module == "courier")
               Assert.Contains(path.Split('/')[0], new[] { "emails", "notifications", "templates", "user-preferences" });
            else
               Assert.StartsWith(module + "/", path);
         }

         var health = method == "GET" && (coreHealth ? path.EndsWith("/health") : path == $"{module}/health");
         var anonymous = health || method == "POST" && path is "iam/authentication/login" or "iam/organizations";
         Assert.True(anonymous == (endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null), action.DisplayName);
         if (anonymous) continue;

         Assert.NotNull(endpoint.Metadata.GetMetadata<IAuthorizeData>());
         // IAM checks the internal API key here. A permission check would recurse.
         if (method == "POST" && path == "iam/authorization/check")
         {
            Assert.Null(endpoint.Metadata.GetMetadata<RequirePermissionAttribute>());
            continue;
         }
         var permission = endpoint.Metadata.GetMetadata<RequirePermissionAttribute>();
         Assert.False(string.IsNullOrWhiteSpace(permission?.Permission), action.DisplayName);
         Assert.StartsWith(module + ".", permission.Permission);
      }
   }

   // Scenario: Report missing Bruno requests
   // Given the controller endpoints and repository request collection
   // When method, version, path and access mode are compared
   // Then the test reports uncovered endpoints for review
   [Fact]
   public void Bruno_ShouldReportMissingRequests()
   {
      var directory = new DirectoryInfo(AppContext.BaseDirectory);
      while (!File.Exists(Path.Combine(directory.FullName, "CoreModularSystem.slnx")))
         directory = directory.Parent ?? throw new DirectoryNotFoundException("Cannot locate backend solution.");
      var collection = Path.Combine(directory.FullName, "tests", "bruno");
      var environment = File.ReadAllText(Path.Combine(collection, "environments", "local-core.bru"));
      var version = Regex.Match(environment, @"(?m)^\s*version:\s*(\S+)").Groups[1].Value;
      var requests = Directory.EnumerateFiles(collection, "*.bru", SearchOption.AllDirectories)
         .Select(file => ParseRequest(File.ReadAllText(file), version)).OfType<BrunoRequest>().ToList();
      var gaps = new List<string>();
      foreach (var endpoint in ControllerRoutes())
      {
         var anonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null;
         var methods = endpoint.Metadata.GetRequiredMetadata<IHttpMethodMetadata>().HttpMethods;
         var template = endpoint.RoutePattern.RawText!.Trim('/');
         var action = endpoint.Metadata.GetRequiredMetadata<ControllerActionDescriptor>();
         var module = action.ControllerTypeInfo.Assembly.GetName().Name!.Split('.')[0].ToLowerInvariant();
         if (module == "core") module = template.Split('/')[2];
         foreach (var route in VersionedPaths(template, action.ControllerTypeInfo, action.MethodInfo))
         foreach (var method in methods)
         {
            if (!requests.Any(request => request.Module == module && request.Method == method && request.Anonymous == anonymous &&
                MatchesPath(route, request.Path)))
               gaps.Add($"{method} /{route} ({(anonymous ? "anonymous" : "authenticated")})");
         }
      }

      var report = $"Bruno coverage — {gaps.Count} missing or mismatched requests\n\n" +
         string.Join("\n", gaps.Order().Select(gap => "    " + gap));
      output.WriteLine(report);
      var summary = Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY");
      if (!string.IsNullOrWhiteSpace(summary))
         File.AppendAllText(summary, "### " + report + "\n");
   }

   // Scenario: Report the versions exposed by each action
   // Given a controller declaring two API versions
   // When Bruno paths are expanded
   // Then an unmapped action covers both versions
   // And a mapped action covers only its specified version
   [Fact]
   public void BrunoPaths_ShouldRespectActionVersionMappings()
   {
      var controller = typeof(VersionProbe);
      const string template = Prefix + "iam/example";
      Assert.Equal(new[] { "api/v1/iam/example", "api/v2/iam/example" },
         VersionedPaths(template, controller, controller.GetMethod(nameof(VersionProbe.All))!).Order());
      Assert.Equal("api/v2/iam/example",
         Assert.Single(VersionedPaths(template, controller, controller.GetMethod(nameof(VersionProbe.Second))!)));
   }

   [ApiVersion(1)]
   [ApiVersion(2)]
   private sealed class VersionProbe
   {
      public void All() { }

      [MapToApiVersion(2)]
      public void Second() { }
   }

   private static IEnumerable<string> VersionedPaths(string template, Type controller, MethodInfo action)
   {
      var mapped = action.GetCustomAttributes<MapToApiVersionAttribute>().SelectMany(attribute => attribute.Versions).ToArray();
      var versions = mapped.Length > 0 ? mapped :
         controller.GetCustomAttributes<ApiVersionAttribute>().SelectMany(attribute => attribute.Versions);
      return versions.Distinct().Select(version =>
         template.Replace("{version:apiVersion}", version.ToString("VVV", CultureInfo.InvariantCulture)));
   }

   private static BrunoRequest? ParseRequest(string text, string version)
   {
      var match = Regex.Match(text, @"(?im)^(\w+)\s*\{\s*url:\s*\{\{host\.(\w+)\}\}/(api/[^?\s]+)");
      var auth = Regex.Match(text, @"(?m)^\s*auth:\s*(none|bearer)\s*$");
      if (!match.Success || !auth.Success) return null;
      var path = match.Groups[3].Value.TrimEnd('/').Replace("{{version}}", version);
      return new BrunoRequest(match.Groups[2].Value, match.Groups[1].Value.ToUpperInvariant(), path,
         auth.Groups[1].Value == "none");
   }

   private static bool MatchesPath(string route, string path)
   {
      var expected = route.Split('/');
      var actual = path.Split('/');
      if (expected.Length != actual.Length) return false;
      foreach (var (segment, value) in expected.Zip(actual))
      {
         if (segment.StartsWith('{'))
         {
            if (value.Length == 0) return false;
            if (segment.Contains(":guid") && !Guid.TryParse(value, out _) &&
                !value.StartsWith("{{") && !value.StartsWith(':')) return false;
         }
         else if (!segment.Equals(value, StringComparison.OrdinalIgnoreCase)) return false;
      }
      return true;
   }

   private sealed record BrunoRequest(string Module, string Method, string Path, bool Anonymous);
}

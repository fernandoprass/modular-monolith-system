using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Core.API.EndToEnd.Tests.CrossModule;

public class ExceptionPrivacyTests
{
   // Scenario: Preserve the public error contract across API handlers
   // Given an isolated HTTP pipeline with the module's actual exception handler
   // And no external logging services
   // When an operation throws with private outer and inner messages
   // Then the response contains only the expected public fields
   // And the local error logs correlate without retaining exception data
   [Theory]
   [InlineData("Core")]
   [InlineData("Shared")]
   [InlineData("IAM")]
   [InlineData("Sentinel")]
   [InlineData("Courier")]
   public async Task Handler_ShouldProtectErrorDetailsAcrossHttpAndLogs(string module)
   {
      // Core and Shared keep their handlers internal.
      var handler = Type.GetType($"{module}.API.Middlewares.GlobalExceptionHandler, {module}.API", throwOnError: true)!;
      var logs = new ErrorLogs();
      using var server = new TestServer(new WebHostBuilder()
         .ConfigureLogging(logging => logging.AddProvider(logs))
         .ConfigureServices(services =>
         {
            services.AddSingleton(typeof(IExceptionHandler), handler);
            services.AddProblemDetails();
         })
         .Configure(app =>
         {
            app.UseExceptionHandler();
            app.Run(context => throw CreateException(context.Request.Path.Value));
         }));
      using var client = server.CreateClient();
      client.DefaultRequestHeaders.Add("X-Request-ID", "private-client-id");
      var ids = new HashSet<string>();

      foreach (var (path, status, message) in new[]
      {
         ("/database", 400, "The change could not be saved."),
         ("/argument", 400, "The request is invalid."),
         ("/unauthorized", 401, "Unauthorized access."),
         ("/unexpected", 500, "An unexpected error occurred.")
      })
      {
         using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);
         var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
         Assert.Equal(status, (int)response.StatusCode);
         Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
         using var json = JsonDocument.Parse(body);
         Assert.Equal(2, json.RootElement.EnumerateObject().Count());
         Assert.Equal(message, json.RootElement.GetProperty("message").GetString());
         Assert.Equal(string.Empty, json.RootElement.GetProperty("details").GetString());
         var id = Assert.Single(response.Headers.GetValues("X-Request-ID"));
         Assert.False(string.IsNullOrWhiteSpace(id));
         Assert.True(ids.Add(id));
         Assert.DoesNotContain("private-", $"{response.Headers}{response.Content.Headers}{body}");
         Assert.Contains(logs.Messages, line => line.Contains(id) && line.Contains("Unhandled"));
      }

      Assert.DoesNotContain(logs.Messages, line => line.Contains("private-"));
   }

   private static Exception CreateException(string? path)
   {
      var inner = new InvalidOperationException("private-inner");
      return path switch
      {
         "/database" => new DbUpdateException("private-outer", inner),
         "/argument" => new ArgumentException("private-outer", inner),
         "/unauthorized" => new UnauthorizedAccessException("private-outer", inner),
         _ => new InvalidOperationException("private-outer", inner)
      };
   }

   private sealed class ErrorLogs : ILoggerProvider, ILogger
   {
      public ConcurrentQueue<string> Messages { get; } = new();
      public ILogger CreateLogger(string categoryName) => this;
      public void Dispose() { }
      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
      public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

      public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
         Exception? exception, Func<TState, Exception?, string> formatter)
      {
         Messages.Enqueue($"{formatter(state, exception)} {exception}");
      }
   }
}

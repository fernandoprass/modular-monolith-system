using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shared.Domain.Interfaces;
using Shared.Infrastructure.ExceptionHandling;
using System.Collections.Concurrent;
using System.Text.Json;

namespace Core.API.EndToEnd.Tests.CrossModule;

public class ExceptionPrivacyTests
{
   private const string FailureRoute = "/failures/{kind}";

   // Scenario: Preserve the public error contract across API handlers
   // Given an isolated HTTP pipeline with the shared exception handler
   // And a recording exception log destination
   // When an operation throws with private outer and inner messages
   // Then the response contains only the expected public fields
   // And the local error logs correlate without retaining exception data
   // And the handler makes one logging attempt with its configured module and route template
   // And a failed logging attempt leaves the public response intact
   [Theory]
   [InlineData("Core")]
   [InlineData("Shared")]
   [InlineData("IAM")]
   [InlineData("Sentinel")]
   [InlineData("Courier")]
   public async Task Handler_ShouldProtectErrorDetailsAcrossHttpAndLogs(string module)
   {
      var logs = new ErrorLogs();
      var publisher = new RecordingPublisher();
      using var server = new TestServer(new WebHostBuilder()
         .ConfigureLogging(logging => logging.AddProvider(logs))
         .ConfigureServices(services =>
         {
            services.AddSharedExceptionHandling(module);
            services.AddScoped<IExceptionSystemLogPublisher>(_ => publisher);
            services.AddRouting();
         })
         .Configure(app =>
         {
            app.UseExceptionHandler();
            app.UseRouting();
            app.UseEndpoints(endpoints =>
            {
               endpoints.MapGet(FailureRoute, (HttpContext context) =>
                  Task.FromException(CreateException(context.Request.RouteValues["kind"] as string)));
            });
         }));
      using var client = server.CreateClient();
      client.DefaultRequestHeaders.Add("X-Request-ID", "private-client-id");
      var ids = new HashSet<string>();

      foreach (var (path, status, message) in new[]
      {
         ("database", 400, "The change could not be saved."),
         ("argument", 400, "The request is invalid."),
         ("unauthorized", 401, "Unauthorized access."),
         ("canceled", 408, "The request was canceled."),
         ("unexpected", 500, "An unexpected error occurred.")
      })
      {
         using var response = await client.GetAsync($"/failures/{path}", TestContext.Current.CancellationToken);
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
         Assert.Contains(logs.Messages, line => line.Contains(id) && line.Contains("Unhandled") && line.Contains(module));
         Assert.Equal(module, logs.ModulesByRequest[id]);
         var dispatched = Assert.Single(publisher.Attempts, attempt => attempt.RequestId == id);
         Assert.Equal(module, dispatched.Module);
         Assert.Equal(FailureRoute, dispatched.Route);
         if (path == "unexpected")
            Assert.Contains(logs.Messages, line => line.Contains(id) && line.Contains("Failed to record"));
      }

      Assert.DoesNotContain(logs.Messages, line => line.Contains("private-"));
      Assert.Equal(ids.Count, publisher.Attempts.Count);
   }

   private static Exception CreateException(string? path)
   {
      var inner = new InvalidOperationException("private-inner");
      return path switch
      {
         "database" => new DbUpdateException("private-outer", inner),
         "argument" => new ArgumentException("private-outer", inner),
         "unauthorized" => new UnauthorizedAccessException("private-outer", inner),
         "canceled" => new OperationCanceledException("private-outer", inner),
         _ => new InvalidOperationException("private-outer", inner)
      };
   }

   private sealed class RecordingPublisher : IExceptionSystemLogPublisher
   {
      public ConcurrentQueue<(string Module, string RequestId, string? Route)> Attempts { get; } = new();

      public Task PublishAsync(string module, HttpContext httpContext, Exception exception, CancellationToken cancellationToken = default)
      {
         Attempts.Enqueue((module, httpContext.TraceIdentifier, httpContext.Features.Get<ExceptionRoute>()?.Template));
         return exception is InvalidOperationException
            ? Task.FromException(new InvalidOperationException("private-publisher-error"))
            : Task.CompletedTask;
      }
   }

   private sealed class ErrorLogs : ILoggerProvider, ILogger
   {
      public ConcurrentQueue<string> Messages { get; } = new();
      public ConcurrentDictionary<string, string> ModulesByRequest { get; } = new();
      public ILogger CreateLogger(string categoryName) => this;
      public void Dispose() { }
      public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
      public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

      public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
         Exception? exception, Func<TState, Exception?, string> formatter)
      {
         Messages.Enqueue($"{formatter(state, exception)} {exception}");
         if (state is IEnumerable<KeyValuePair<string, object?>> fields)
         {
            var properties = fields.ToDictionary();
            if (properties.GetValueOrDefault("ExceptionType") is string &&
                properties.GetValueOrDefault("RequestId") is string requestId &&
                properties.GetValueOrDefault("Module") is string module)
               ModulesByRequest[requestId] = module;
         }
      }
   }
}

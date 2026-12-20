using FluentAssertions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NSubstitute;
using Shared.Application.Contracts;
using Shared.Infrastructure.ExceptionHandling;
using System.Text.Json;

namespace Shared.Infrastructure.Tests.ExceptionHandling;

public class SentinelDiagnosticsTests
{
   [Fact]
   public void Create_ShouldRetainDatabaseCauseAndRouteWithoutRowData()
   {
      var context = TestHttpContextFactory.Create(statusCode: 400);
      var features = new FeatureCollection();
      features.Set(new ExceptionRoute("api/users/{id:guid}"));
      context.Features.Returns(features);
      var database = new PostgresException("private-row", "ERROR", "ERROR", "23503",
         detail: "private-detail", constraintName: "fk_user_roles_roles_role_id");
      var failure = new DbUpdateException("Password=private-password", database);
      Action operation = () => throw failure;
      var thrown = operation.Should().Throw<DbUpdateException>().Which;

      var entry = SystemLogEventFactory.Create("Core", context, thrown, Substitute.For<IUserContext>());

      entry.Properties.Should().Contain("sqlState", "23503")
         .And.Contain("constraintName", "fk_user_roles_roles_role_id")
         .And.Contain("route", "api/users/{id:guid}");
      entry.StackTrace.Should().Contain(nameof(SentinelDiagnosticsTests)).And.NotContain(".cs:");
      var serialized = JsonSerializer.Serialize(entry);
      serialized.Should().Contain("Foreign key violation.").And.Contain("PostgresException")
         .And.NotContain("private-");
   }

   [Fact]
   public void Create_ShouldPreserveReviewedMessagesAndSuppressArbitraryInnerText()
   {
      var cause = new InvalidOperationException("Invalid override type",
         new ArgumentException("unlabelledcredential"));
      var failure = new InvalidOperationException("Authorization: Bearer private-token", cause);
      var entry = SystemLogEventFactory.Create("IAM", TestHttpContextFactory.Create(), failure,
         Substitute.For<IUserContext>());

      JsonSerializer.Serialize(entry.Properties["causes"]).Should().Contain("Invalid override type")
         .And.Contain("ArgumentException").And.Contain("[redacted]")
         .And.NotContain("unlabelledcredential").And.NotContain("private-token");
   }
}

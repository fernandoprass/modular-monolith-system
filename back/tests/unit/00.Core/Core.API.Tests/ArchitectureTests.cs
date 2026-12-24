using FluentAssertions;
using Shared.Domain.Interfaces;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml.Linq;

namespace Core.API.Tests;

public class ArchitectureTests
{
   [Fact]
   public void ProductionProjects_ShouldReferenceOnlyAllowedLayers()
   {
      var backend = new DirectoryInfo(AppContext.BaseDirectory);
      while (!File.Exists(Path.Combine(backend.FullName, "CoreModularSystem.slnx")))
         backend = backend.Parent ?? throw new DirectoryNotFoundException("Cannot locate backend solution.");

      var projects = Directory.GetFiles(Path.Combine(backend.FullName, "src"), "*.csproj", SearchOption.AllDirectories)
         .ToDictionary(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase);
      projects.Keys.Should().Contain("Core.API", "Shared.Domain", "DatabaseSeeder");
      var violations = new List<string>();
      foreach (var (name, path) in projects)
      {
         var allowed = AllowedReferences(name, projects.Keys);
         foreach (var reference in XDocument.Load(path).Descendants("ProjectReference"))
         {
            var include = reference.Attribute("Include")?.Value;
            if (include == null) continue;
            var target = Path.GetFullPath(include.Replace('\\', '/'), Path.GetDirectoryName(path)!);
            var dependency = Path.GetFileNameWithoutExtension(target);
            if (!allowed.Contains(dependency) || !projects.TryGetValue(dependency, out var actual) ||
                !string.Equals(actual, target, StringComparison.OrdinalIgnoreCase))
               violations.Add($"{name} -> {include}");
         }
      }

      violations.Should().BeEmpty("production references must follow the module dependency rules");
   }

   private static HashSet<string> AllowedReferences(string project, IEnumerable<string> projects)
   {
      if (project == "DatabaseSeeder")
         return ["Shared.Infrastructure", "Sentinel.Domain", "IAM.Infrastructure", "Courier.Domain", "Courier.Infrastructure"];
      if (project == "Core.API")
         return projects.Where(name => name != project && name.EndsWith(".API", StringComparison.Ordinal)).ToHashSet();

      var module = project[..project.LastIndexOf('.')];
      return project switch
      {
         "Shared.Domain" => [],
         "Shared.Application" => ["Shared.Domain"],
         "Shared.Infrastructure" => ["Shared.Domain", "Shared.Application"],
         "Shared.API" => ["Shared.Domain", "Shared.Application", "Shared.Infrastructure"],
         _ when project.EndsWith(".Domain") => ["Shared.Domain"],
         _ when project.EndsWith(".Application") => [$"{module}.Domain", "Shared.Domain", "Shared.Application"],
         _ when project.EndsWith(".Infrastructure") =>
            [$"{module}.Domain", $"{module}.Application", "Shared.Domain", "Shared.Application", "Shared.Infrastructure"],
         _ when project.EndsWith(".API") =>
            [$"{module}.Domain", $"{module}.Application", $"{module}.Infrastructure",
             "Shared.Domain", "Shared.Application", "Shared.Infrastructure"],
         _ => throw new InvalidOperationException($"Define the dependency policy for {project}.")
      };
   }

   [Fact]
   public void BusinessApplications_ShouldUseEventLoggerForAuditAndSystemLogs()
   {
      var applications = Directory.GetFiles(AppContext.BaseDirectory, "*.Application.dll")
         .Where(path => Path.GetFileName(path) != "Shared.Application.dll").ToArray();
      applications.Select(Path.GetFileName).Should().Contain("IAM.Application.dll", "Courier.Application.dll", "Sentinel.Application.dll");
      foreach (var application in applications)
      {
         using var stream = File.OpenRead(application);
         using var assembly = new PEReader(stream);
         var metadata = assembly.GetMetadataReader();
         // Member references include calls inside compiler-generated async state machines.
         foreach (var handle in metadata.MemberReferences)
         {
            var member = metadata.GetMemberReference(handle);
            if (member.Parent.Kind != HandleKind.TypeReference) continue;
            var type = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
            if (metadata.GetString(type.Name) != nameof(IEventPublisher) ||
                metadata.GetString(type.Namespace) != typeof(IEventPublisher).Namespace) continue;

            string[] forbidden = [nameof(IEventPublisher.PublishAuditLogEventAsync), nameof(IEventPublisher.PublishSystemLogEventAsync)];
            forbidden.Should().NotContain(metadata.GetString(member.Name),
               $"{Path.GetFileName(application)} must use IEventLogger for audit and system logs");
         }
      }
   }
}

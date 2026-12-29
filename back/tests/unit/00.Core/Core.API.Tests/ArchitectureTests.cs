using FluentAssertions;
using Shared.Domain.Interfaces;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace Core.API.Tests;

public class ArchitectureTests
{
   [Fact]
   public async Task ProductionProjects_ShouldReferenceOnlyAllowedLayers()
   {
      var backend = new DirectoryInfo(AppContext.BaseDirectory);
      while (!File.Exists(Path.Combine(backend.FullName, "CoreModularSystem.slnx")))
         backend = backend.Parent ?? throw new DirectoryNotFoundException("Cannot locate backend solution.");

      var projects = Directory.GetFiles(Path.Combine(backend.FullName, "src"), "*.csproj", SearchOption.AllDirectories)
         .ToDictionary(path => Path.GetFileNameWithoutExtension(path), StringComparer.OrdinalIgnoreCase);

      projects.Remove("DatabaseSeeder"); // Remove DatabaseSeeder from the list of projects to evaluate
      projects.Keys.Should().Contain(new[] { "Core.API", "Shared.Domain", "IAM.Application" });
      var violations = new System.Collections.Concurrent.ConcurrentBag<string>();
      var options = new ParallelOptions { MaxDegreeOfParallelism = 3, CancellationToken = TestContext.Current.CancellationToken };
      await Parallel.ForEachAsync(projects, options, async (project, token) =>
      {
         var (name, path) = project;
         var allowed = AllowedReferences(name, projects.Keys);
         foreach (var target in await EvaluateReferencesAsync(path, token))
         {
            var dependency = Path.GetFileNameWithoutExtension(target);
            if (!allowed.Contains(dependency) || !projects.TryGetValue(dependency, out var actual) ||
                !string.Equals(actual, target, StringComparison.OrdinalIgnoreCase))
               violations.Add($"{name} -> {target}");
         }
      });

      violations.Should().BeEmpty("production references must follow the module dependency rules");
   }

   [Fact]
   public async Task EvaluatedReferences_ShouldIncludeImportedDependencies()
   {
      var directory = Directory.CreateTempSubdirectory();
      try
      {
         var project = Path.Combine(directory.FullName, "IAM.Domain.csproj");
         File.WriteAllText(project, """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");
         File.WriteAllText(Path.Combine(directory.FullName, "Directory.Build.targets"), """
            <Project>
               <ItemGroup Condition="'$(MSBuildProjectName)' == 'IAM.Domain'">
                  <ProjectReference Include="$(MSBuildThisFileDirectory)Shared.Application.csproj" />
               </ItemGroup>
            </Project>
            """);

         var references = await EvaluateReferencesAsync(project, TestContext.Current.CancellationToken);
         references.Should().Equal(Path.Combine(directory.FullName, "Shared.Application.csproj"));
      }
      finally
      {
         directory.Delete(recursive: true);
      }
   }

   private static async Task<string[]> EvaluateReferencesAsync(string project, CancellationToken token)
   {
      var configuration = typeof(ArchitectureTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
      using var process = Process.Start(new ProcessStartInfo("dotnet")
      {
         WorkingDirectory = AppContext.BaseDirectory,
         ArgumentList = { "msbuild", project, "-nologo", "-getItem:ProjectReference", $"-property:Configuration={configuration}" },
         RedirectStandardOutput = true,
         RedirectStandardError = true,
         UseShellExecute = false
      })!;
      var output = process.StandardOutput.ReadToEndAsync(token);
      var errors = process.StandardError.ReadToEndAsync(token);
      await process.WaitForExitAsync(token);
      if (process.ExitCode != 0)
         throw new InvalidOperationException($"MSBuild evaluation failed for {project}: {await errors} {await output}");

      using var result = JsonDocument.Parse(await output);
      return result.RootElement.GetProperty("Items").GetProperty("ProjectReference").EnumerateArray()
         .Select(item => item.GetProperty("FullPath").GetString()!).ToArray();
   }

   private static HashSet<string> AllowedReferences(string project, IEnumerable<string> projects)
   {
      //if (project == "DatabaseSeeder")
      //   return ["Shared.Infrastructure", "Sentinel.Domain", "IAM.Infrastructure", "Courier.Domain", "Courier.Infrastructure"];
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
      applications.Select(Path.GetFileName).Should().Contain(new[] { "IAM.Application.dll", "Courier.Application.dll", "Sentinel.Application.dll" });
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

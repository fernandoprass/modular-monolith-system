using FluentAssertions;
using System.Xml.Linq;

namespace CRM.API.Tests;

public class LayerTests
{
   [Fact]
   public void ProjectReferencesStayWithinAllowedLayers()
   {
      var project = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Layer.csproj.xml"));
      var references = project.Descendants("ProjectReference")
         .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')));

      references.Should().BeEquivalentTo(new[] { "CRM.Domain", "CRM.Application", "CRM.Infrastructure", "Shared.Domain", "Shared.Application", "Shared.Infrastructure" });
   }
}

using FluentAssertions;
using System.Xml.Linq;

namespace Contacts.API.Tests;

public class LayerTests
{
   [Fact]
   public void ProjectReferencesStayWithinAllowedLayers()
   {
      var project = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Layer.csproj.xml"));
      var references = project.Descendants("ProjectReference")
         .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')));

      references.Should().BeEquivalentTo(new[] { "Contacts.Domain", "Contacts.Application", "Contacts.Infrastructure", "Shared.Domain", "Shared.Application", "Shared.Infrastructure" });
   }
}

using System.Xml.Linq;

namespace Nodbill.ArchitectureTests.Dependencies;

/// <summary>The project reference table in docs/backend-architecture.md.</summary>
public class ProjectReferenceTests
{
    private static readonly string Source = Path.Combine(Root(), "src");

    [Theory]
    [InlineData("Domain", "")]
    [InlineData("Application", "Domain")]
    [InlineData("Infrastructure", "Application Domain")]
    [InlineData("Contracts", "")]
    [InlineData("Api", "Application Contracts Infrastructure")]
    public void Projects_reference_only_what_they_may(string project, string expected) => Assert.Equal(expected, string.Join(' ',
        Items(project, "ProjectReference").Select(r => Path.GetFileNameWithoutExtension(r.Replace('\\', '/')).Replace("Nodbill.", "")).Order()));

    [Theory, InlineData("Domain"), InlineData("Contracts")]
    public void Domain_and_contracts_use_no_packages(string project) => Assert.Empty(Items(project, "PackageReference"));

    [Fact]
    public void Test_people_are_not_in_the_product() => Assert.DoesNotContain(
        Directory.EnumerateFiles(Source, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")),
        f => File.ReadAllText(f).Contains("TestSignIn"));

    private static IEnumerable<string> Items(string project, string kind) =>
        XDocument.Load(Path.Combine(Source, $"Nodbill.{project}", $"Nodbill.{project}.csproj")).Descendants(kind).Select(x => x.Attribute("Include")!.Value);

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Nodbill.slnx"))) folder = folder.Parent ?? throw new InvalidOperationException("Nodbill.slnx was not found.");
        return folder.FullName;
    }
}

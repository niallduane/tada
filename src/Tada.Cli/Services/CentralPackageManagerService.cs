using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Tada.Cli.Services;

public record CentralPackageManagerMigrationResult(
    string PackagesPropsPath,
    IReadOnlyList<string> MigratedProjects,
    IReadOnlyDictionary<string, string> PackageVersions,
    IReadOnlyList<string> Warnings);

public class CentralPackageManagerService
{
    private const string PackagesPropsFileName = "Directory.Packages.props";

    private readonly List<string> _warnings = [];

    /// <summary>
    /// Reads every project out of a .slnx solution file, moves each PackageReference version into a
    /// Directory.Packages.props alongside the solution, and strips the versions from the projects.
    /// </summary>
    public CentralPackageManagerMigrationResult Migrate(string solutionFilePath, bool dryRun = false)
    {
        _warnings.Clear();

        var solutionPath = Path.GetFullPath(solutionFilePath);

        if (!File.Exists(solutionPath))
        {
            throw new FileNotFoundException($"Solution file not found: {solutionPath}", solutionPath);
        }

        if (!solutionPath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Expected a .slnx solution file but got: {solutionPath}", nameof(solutionFilePath));
        }

        var solutionDirectory = Path.GetDirectoryName(solutionPath)!;
        var packagesPropsPath = Path.Combine(solutionDirectory, PackagesPropsFileName);
        var projectPaths = ReadProjectPaths(solutionPath, solutionDirectory);

        if (projectPaths.Count == 0)
        {
            ConsoleWriter.Warning($"No projects found in {Path.GetFileName(solutionPath)}");
            return new CentralPackageManagerMigrationResult(packagesPropsPath, [], new Dictionary<string, string>(), _warnings);
        }

        ConsoleWriter.Start($"Migrating {projectPaths.Count} project(s) to central package management");

        var packageVersions = ReadExistingPackageVersions(packagesPropsPath);
        var migratedProjects = new List<string>();

        foreach (var projectPath in projectPaths)
        {
            if (!IsUnderDirectory(solutionDirectory, projectPath))
            {
                _warnings.Add($"{Path.GetFileName(projectPath)} sits outside the solution directory so {PackagesPropsFileName} will not apply to it");
            }

            if (MigrateProject(projectPath, packageVersions, dryRun))
            {
                migratedProjects.Add(projectPath);
            }
        }

        if (!dryRun)
        {
            WritePackagesProps(packagesPropsPath, packageVersions);
        }

        foreach (var warning in _warnings)
        {
            ConsoleWriter.Warning(warning);
        }

        ConsoleWriter.Success(
            dryRun ? "Dry run complete, no files were changed" : $"Wrote {packageVersions.Count} package version(s) to {PackagesPropsFileName}",
            $"Projects updated: {migratedProjects.Count}");

        return new CentralPackageManagerMigrationResult(packagesPropsPath, migratedProjects, packageVersions, _warnings);
    }

    private List<string> ReadProjectPaths(string solutionPath, string solutionDirectory)
    {
        var solution = XDocument.Load(solutionPath);
        var projectPaths = new List<string>();

        foreach (var project in solution.Descendants().Where(element => element.Name.LocalName == "Project"))
        {
            var pathAttribute = project.Attributes()
                .FirstOrDefault(attribute => string.Equals(attribute.Name.LocalName, "Path", StringComparison.OrdinalIgnoreCase));

            if (pathAttribute is null || string.IsNullOrWhiteSpace(pathAttribute.Value))
            {
                continue;
            }

            var relativePath = pathAttribute.Value
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);

            var projectPath = Path.GetFullPath(Path.Combine(solutionDirectory, relativePath));

            if (!File.Exists(projectPath))
            {
                _warnings.Add($"Project listed in the solution was not found on disk: {projectPath}");
                continue;
            }

            if (!projectPaths.Contains(projectPath))
            {
                projectPaths.Add(projectPath);
            }
        }

        return projectPaths;
    }

    private bool MigrateProject(string projectPath, Dictionary<string, string> packageVersions, bool dryRun)
    {
        var project = XDocument.Load(projectPath, LoadOptions.PreserveWhitespace);

        if (project.Root is null)
        {
            _warnings.Add($"Skipped {Path.GetFileName(projectPath)} because it has no root element");
            return false;
        }

        var msbuildNamespace = project.Root.GetDefaultNamespace();
        var packageReferences = project.Root.Descendants(msbuildNamespace + "PackageReference").ToList();
        var changed = false;

        foreach (var packageReference in packageReferences)
        {
            var packageName = GetAttributeValue(packageReference, "Include") ?? GetAttributeValue(packageReference, "Update");

            if (string.IsNullOrWhiteSpace(packageName))
            {
                continue;
            }

            var versionAttribute = packageReference.Attributes()
                .FirstOrDefault(attribute => string.Equals(attribute.Name.LocalName, "Version", StringComparison.OrdinalIgnoreCase));

            var versionElement = packageReference.Elements()
                .FirstOrDefault(element => string.Equals(element.Name.LocalName, "Version", StringComparison.OrdinalIgnoreCase));

            var version = versionAttribute?.Value ?? versionElement?.Value;

            if (string.IsNullOrWhiteSpace(version))
            {
                continue;
            }

            if (version.Contains("$("))
            {
                _warnings.Add($"{packageName} in {Path.GetFileName(projectPath)} uses the MSBuild property version '{version}' and was left in place");
                continue;
            }

            RecordPackageVersion(packageVersions, packageName, version.Trim(), projectPath);

            versionAttribute?.Remove();

            if (versionElement is not null)
            {
                RemoveElementAndSurroundingWhitespace(versionElement);
            }

            changed = true;
        }

        if (!changed)
        {
            return false;
        }

        ConsoleWriter.Generate($"Migrated {Path.GetFileName(projectPath)}");

        if (!dryRun)
        {
            SavePreservingFormatting(project, projectPath);
        }

        return true;
    }

    private void RecordPackageVersion(Dictionary<string, string> packageVersions, string packageName, string version, string projectPath)
    {
        if (!packageVersions.TryGetValue(packageName, out var existingVersion))
        {
            packageVersions[packageName] = version;
            return;
        }

        if (existingVersion == version)
        {
            return;
        }

        var highestVersion = CompareVersions(version, existingVersion) > 0 ? version : existingVersion;

        _warnings.Add($"{packageName} is referenced as {existingVersion} and {version} ({Path.GetFileName(projectPath)}), using {highestVersion}");

        packageVersions[packageName] = highestVersion;
    }

    private static Dictionary<string, string> ReadExistingPackageVersions(string packagesPropsPath)
    {
        var packageVersions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!File.Exists(packagesPropsPath))
        {
            return packageVersions;
        }

        var existingProps = XDocument.Load(packagesPropsPath);

        if (existingProps.Root is null)
        {
            return packageVersions;
        }

        var msbuildNamespace = existingProps.Root.GetDefaultNamespace();

        foreach (var packageVersion in existingProps.Root.Descendants(msbuildNamespace + "PackageVersion"))
        {
            var packageName = GetAttributeValue(packageVersion, "Include");
            var version = GetAttributeValue(packageVersion, "Version");

            if (!string.IsNullOrWhiteSpace(packageName) && !string.IsNullOrWhiteSpace(version))
            {
                packageVersions[packageName] = version;
            }
        }

        return packageVersions;
    }

    private static void WritePackagesProps(string packagesPropsPath, Dictionary<string, string> packageVersions)
    {
        var document = File.Exists(packagesPropsPath) ? XDocument.Load(packagesPropsPath) : new XDocument(new XElement("Project"));
        var root = document.Root!;
        var msbuildNamespace = root.GetDefaultNamespace();

        EnsureCentralPackageManagementEnabled(root, msbuildNamespace);

        var itemGroup = root.Elements(msbuildNamespace + "ItemGroup")
            .FirstOrDefault(group => group.Elements(msbuildNamespace + "PackageVersion").Any());

        if (itemGroup is null)
        {
            itemGroup = new XElement(msbuildNamespace + "ItemGroup");
            root.Add(itemGroup);
        }

        itemGroup.Elements(msbuildNamespace + "PackageVersion").Remove();

        foreach (var package in packageVersions.OrderBy(package => package.Key, StringComparer.OrdinalIgnoreCase))
        {
            itemGroup.Add(new XElement(
                msbuildNamespace + "PackageVersion",
                new XAttribute("Include", package.Key),
                new XAttribute("Version", package.Value)));
        }

        SaveIndented(document, packagesPropsPath);
    }

    private static void EnsureCentralPackageManagementEnabled(XElement root, XNamespace msbuildNamespace)
    {
        var existingProperty = root.Descendants(msbuildNamespace + "ManagePackageVersionsCentrally").FirstOrDefault();

        if (existingProperty is not null)
        {
            existingProperty.Value = "true";
            return;
        }

        var propertyGroup = root.Elements(msbuildNamespace + "PropertyGroup").FirstOrDefault();

        if (propertyGroup is null)
        {
            propertyGroup = new XElement(msbuildNamespace + "PropertyGroup");
            root.AddFirst(propertyGroup);
        }

        propertyGroup.Add(new XElement(msbuildNamespace + "ManagePackageVersionsCentrally", "true"));
    }

    private static void RemoveElementAndSurroundingWhitespace(XElement element)
    {
        var parent = element.Parent;

        if (element.PreviousNode is XText leadingWhitespace && string.IsNullOrWhiteSpace(leadingWhitespace.Value))
        {
            leadingWhitespace.Remove();
        }

        element.Remove();

        if (parent is not null && !parent.Elements().Any() && string.IsNullOrWhiteSpace(parent.Value))
        {
            parent.RemoveNodes();
        }
    }

    private static string? GetAttributeValue(XElement element, string attributeName) =>
        element.Attributes()
            .FirstOrDefault(attribute => string.Equals(attribute.Name.LocalName, attributeName, StringComparison.OrdinalIgnoreCase))
            ?.Value;

    private static bool IsUnderDirectory(string directory, string filePath)
    {
        var fullDirectory = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(filePath).StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase);
    }

    private static void SavePreservingFormatting(XDocument document, string path) =>
        Save(document, path, indent: false);

    private static void SaveIndented(XDocument document, string path) =>
        Save(document, path, indent: true);

    private static void Save(XDocument document, string path, bool indent)
    {
        var settings = new XmlWriterSettings
        {
            Indent = indent,
            IndentChars = "  ",
            NewLineChars = "\n",
            OmitXmlDeclaration = document.Declaration is null,
            Encoding = new UTF8Encoding(false)
        };

        using (var writer = XmlWriter.Create(path, settings))
        {
            document.Save(writer);
        }

        if (indent)
        {
            File.AppendAllText(path, "\n");
        }
    }

    /// <summary>
    /// Compares two NuGet versions, treating a release as higher than any prerelease of the same core version.
    /// </summary>
    private static int CompareVersions(string left, string right)
    {
        var (leftCore, leftPrerelease) = SplitVersion(left);
        var (rightCore, rightPrerelease) = SplitVersion(right);

        var coreComparison = CompareCoreVersions(leftCore, rightCore);

        if (coreComparison != 0)
        {
            return coreComparison;
        }

        if (leftPrerelease.Length == 0 && rightPrerelease.Length == 0)
        {
            return 0;
        }

        if (leftPrerelease.Length == 0)
        {
            return 1;
        }

        if (rightPrerelease.Length == 0)
        {
            return -1;
        }

        return ComparePrereleases(leftPrerelease, rightPrerelease);
    }

    private static (string Core, string Prerelease) SplitVersion(string version)
    {
        var withoutMetadata = version.Split('+')[0].Trim();
        var separatorIndex = withoutMetadata.IndexOf('-');

        return separatorIndex < 0
            ? (withoutMetadata, string.Empty)
            : (withoutMetadata[..separatorIndex], withoutMetadata[(separatorIndex + 1)..]);
    }

    private static int CompareCoreVersions(string left, string right)
    {
        var leftParts = left.Split('.');
        var rightParts = right.Split('.');
        var partCount = Math.Max(leftParts.Length, rightParts.Length);

        for (var index = 0; index < partCount; index++)
        {
            var leftPart = index < leftParts.Length ? leftParts[index] : "0";
            var rightPart = index < rightParts.Length ? rightParts[index] : "0";

            if (!int.TryParse(leftPart, out var leftNumber) || !int.TryParse(rightPart, out var rightNumber))
            {
                var textComparison = string.CompareOrdinal(leftPart, rightPart);

                if (textComparison != 0)
                {
                    return textComparison;
                }

                continue;
            }

            if (leftNumber != rightNumber)
            {
                return leftNumber.CompareTo(rightNumber);
            }
        }

        return 0;
    }

    private static int ComparePrereleases(string left, string right)
    {
        var leftIdentifiers = left.Split('.');
        var rightIdentifiers = right.Split('.');
        var identifierCount = Math.Max(leftIdentifiers.Length, rightIdentifiers.Length);

        for (var index = 0; index < identifierCount; index++)
        {
            if (index >= leftIdentifiers.Length)
            {
                return -1;
            }

            if (index >= rightIdentifiers.Length)
            {
                return 1;
            }

            var leftIsNumeric = int.TryParse(leftIdentifiers[index], out var leftNumber);
            var rightIsNumeric = int.TryParse(rightIdentifiers[index], out var rightNumber);

            if (leftIsNumeric && rightIsNumeric)
            {
                if (leftNumber != rightNumber)
                {
                    return leftNumber.CompareTo(rightNumber);
                }

                continue;
            }

            if (leftIsNumeric != rightIsNumeric)
            {
                return leftIsNumeric ? -1 : 1;
            }

            var comparison = string.CompareOrdinal(leftIdentifiers[index], rightIdentifiers[index]);

            if (comparison != 0)
            {
                return comparison;
            }
        }

        return 0;
    }
}

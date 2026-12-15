/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Program.cs
    File description: Program.cs implementation

    Created by: Senparc - 20261129

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261205
    Change description: v1.0.3-preview.4 Align template projection metadata with the current source layout

    Modified by: Senparc - 20261206
    Change description: v1.0.4-preview.7 repair local package restore and recognize already-generated target files

    Modified by: Senparc - 20261214
    Change description: v1.0.5-preview.6 Restore source packages with the Release build configuration.

    Modified by: Senparc - 20261214
    Change description: v1.0.6-preview.6 Resolve source package versions from solution projects.

    Modified by: Senparc - 20261214
    Change description: v1.0.7-preview.6 Validate standalone template dependencies and exclude runtime artifacts.

    Modified by: Senparc - 20261215
    Change description: Remove obsolete source packages from projected target projects.

----------------------------------------------------------------*/

using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

var parsed = ProjectionArguments.Parse(args);
if (parsed.ShowHelp)
{
    ProjectionArguments.PrintHelp();
    return 0;
}

try
{
    var repoRoot = FindRepositoryRoot(parsed.RepositoryRoot ?? Directory.GetCurrentDirectory());
    var manifestPath = ResolvePath(repoRoot, parsed.ManifestPath ?? "tools/NcfTemplateProjection/template-projection.json");
    var manifest = ProjectionManifest.Load(manifestPath);
    var sourceRoot = ResolvePath(repoRoot, parsed.SourceRoot ?? manifest.SourceRoot);
    var targetRoot = ResolvePath(repoRoot, parsed.TargetRoot ?? manifest.TargetRoot);
    var targetRepositoryRoot = ResolvePath(
        repoRoot,
        parsed.TargetRepositoryRoot ?? manifest.TargetRepositoryRoot);

    var projection = new TemplateProjection(
        manifest,
        repoRoot,
        sourceRoot,
        targetRoot,
        targetRepositoryRoot,
        parsed);
    var result = parsed.Command switch
    {
        ProjectionCommand.Plan => projection.Plan(),
        ProjectionCommand.Check => projection.Check(),
        ProjectionCommand.Generate => projection.Generate(),
        _ => throw new InvalidOperationException($"Unknown command: {parsed.Command}")
    };

    Console.WriteLine(result.Summary);
    foreach (var warning in result.Warnings.Take(80))
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"warning: {warning}");
        Console.ResetColor();
    }
    if (result.Warnings.Count > 80)
    {
        Console.WriteLine($"warning: {result.Warnings.Count - 80} additional warning(s) suppressed.");
    }

    if (result.Errors.Count > 0)
    {
        foreach (var error in result.Errors.Take(80))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"error: {error}");
            Console.ResetColor();
        }
        if (result.Errors.Count > 80)
        {
            Console.WriteLine($"error: {result.Errors.Count - 80} additional error(s) suppressed.");
        }

        return 1;
    }

    return 0;
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.Error.WriteLine($"error: {ex.Message}");
    Console.ResetColor();
    return 1;
}

static string FindRepositoryRoot(string startPath)
{
    var directory = new DirectoryInfo(Path.GetFullPath(startPath));
    while (directory != null)
    {
        if (File.Exists(Path.Combine(directory.FullName, "src", "NcfPackageSources.sln"))
            || File.Exists(Path.Combine(directory.FullName, "README.md")))
        {
            return directory.FullName;
        }

        directory = directory.Parent;
    }

    throw new DirectoryNotFoundException(
        $"Unable to locate the NcfPackageSources repository root from '{startPath}'.");
}

static string ResolvePath(string repoRoot, string path)
{
    if (Path.IsPathRooted(path))
    {
        return Path.GetFullPath(path);
    }

    return Path.GetFullPath(Path.Combine(repoRoot, path));
}

static class ProjectionToolInfo
{
    public const string ToolVersion = "1.1.0";
}

enum ProjectionCommand
{
    Plan,
    Check,
    Generate
}

sealed record ProjectionArguments(
    ProjectionCommand Command,
    string? RepositoryRoot,
    string? ManifestPath,
    string? SourceRoot,
    string? TargetRoot,
    string? TargetRepositoryRoot,
    string PackageVersionMode,
    string VersionBump,
    bool AllowDirtyTarget,
    bool Prune,
    bool PackLocalPackages,
    bool ShowHelp)
{
    public static ProjectionArguments Parse(string[] args)
    {
        if (args.Length == 0 || args.Any(x => x is "-h" or "--help"))
        {
            return new ProjectionArguments(
                ProjectionCommand.Plan, null, null, null, null, null, "target", "none", false, false, false, true);
        }

        var command = args[0].ToLowerInvariant() switch
        {
            "plan" => ProjectionCommand.Plan,
            "check" => ProjectionCommand.Check,
            "generate" => ProjectionCommand.Generate,
            _ => throw new ArgumentException(
                "The first argument must be one of: plan, check, generate.")
        };

        string? repositoryRoot = null;
        string? manifestPath = null;
        string? sourceRoot = null;
        string? targetRoot = null;
        string? targetRepositoryRoot = null;
        var packageVersionMode = "target";
        var versionBump = "none";
        var allowDirtyTarget = false;
        var prune = command == ProjectionCommand.Generate;
        var packLocalPackages = false;

        for (var index = 1; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--repository-root":
                    repositoryRoot = ReadValue(args, ref index);
                    break;
                case "--manifest":
                    manifestPath = ReadValue(args, ref index);
                    break;
                case "--source-root":
                    sourceRoot = ReadValue(args, ref index);
                    break;
                case "--target-root":
                    targetRoot = ReadValue(args, ref index);
                    break;
                case "--target-repository-root":
                    targetRepositoryRoot = ReadValue(args, ref index);
                    break;
                case "--package-version-mode":
                    packageVersionMode = ReadValue(args, ref index).ToLowerInvariant();
                    if (packageVersionMode is not ("target" or "source"))
                    {
                        throw new ArgumentException(
                            "--package-version-mode must be 'target' or 'source'.");
                    }
                    break;
                case "--version-bump":
                    versionBump = ReadValue(args, ref index).ToLowerInvariant();
                    if (versionBump is not ("none" or "patch" or "minor" or "major"))
                    {
                        throw new ArgumentException(
                            "--version-bump must be 'none', 'patch', 'minor', or 'major'.");
                    }
                    break;
                case "--allow-dirty-target":
                    allowDirtyTarget = true;
                    break;
                case "--prune":
                    prune = true;
                    break;
                case "--no-prune":
                    prune = false;
                    break;
                case "--pack-local-packages":
                    packLocalPackages = true;
                    break;
                default:
                    throw new ArgumentException($"Unknown argument '{args[index]}'.");
            }
        }

        return new ProjectionArguments(
            command,
            repositoryRoot,
            manifestPath,
            sourceRoot,
            targetRoot,
            targetRepositoryRoot,
            packageVersionMode,
            versionBump,
            allowDirtyTarget,
            prune,
            packLocalPackages,
            false);
    }

    public static void PrintHelp()
    {
        Console.WriteLine(
            """
            NCF Template Projection Tool

            Usage:
              dotnet run --project tools/NcfTemplateProjection -- plan [options]
              dotnet run --project tools/NcfTemplateProjection -- check [options]
              dotnet run --project tools/NcfTemplateProjection -- generate [options]

            Options:
              --repository-root <path>       NcfPackageSources repository root
              --manifest <path>              Projection manifest
              --source-root <path>           Baseline source root
              --target-root <path>           NCF backend target root
              --target-repository-root <path> NCF repository root
              --package-version-mode <mode>  target (default) or source
              --version-bump <mode>          none (default), patch, minor, or major
              --allow-dirty-target           Allow overwriting dirty target files
              --prune                        Delete owned target files absent from source
              --no-prune                     Keep owned target files absent from source
              --pack-local-packages          Pack NcfPackageSources into a local feed first

            Commands:
              plan       Print the expected projection without changing files
              check      Compare the projection with the target and fail on drift
              generate   Apply the projection after safety checks
            """);
    }

    private static string ReadValue(string[] args, ref int index)
    {
        if (index + 1 >= args.Length)
        {
            throw new ArgumentException($"Missing value for '{args[index]}'.");
        }

        index++;
        return args[index];
    }
}

sealed class ProjectionManifest
{
    public int SchemaVersion { get; init; } = 1;
    public string SourceRoot { get; init; } = "tools/NcfWebAdminBaseline";
    public string TargetRoot { get; init; } = "../NCF/src/back-end";
    public string TargetRepositoryRoot { get; init; } = "../NCF";
    public string GeneratedMarkerFile { get; init; } = ".ncf-template-projection.json";
    public string VersionConfigPath { get; init; } = "tools/NcfTemplateProjection/template-version.json";
    public string TemplateProjectPath { get; init; } = "src/NCF.Template.csproj";
    public string SourceSolutionPath { get; init; } = string.Empty;
    public string SolutionPath { get; init; } = "src/back-end/NCF.sln";
    public string LogDirectory { get; init; } = "tools/NcfTemplateProjection/logs";
    public string LocalPackageFeedPath { get; init; } = "tools/NcfTemplateProjection/local-feed";
    public string StateDirectory { get; init; } = "tools/NcfTemplateProjection/state";
    public string StateFileName { get; init; } = "last-projection.json";
    public List<string> IgnoredRelativePaths { get; init; } = [];
    public List<string> ObsoleteTargetPaths { get; init; } = [];
    public List<string> ObsoletePackageReferences { get; init; } = [];
    public List<string> PreservedTargetPaths { get; init; } = [];
    public List<string> OwnedPrefixes { get; init; } = [];
    public List<ProjectProjection> Projects { get; init; } = [];
    public List<LocalProjectProjection> LocalProjects { get; init; } = [];

    public static ProjectionManifest Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Projection manifest was not found.", path);
        }

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };
        var manifest = JsonSerializer.Deserialize<ProjectionManifest>(
            File.ReadAllText(path), options);

        if (manifest == null || manifest.SchemaVersion != 1)
        {
            throw new InvalidDataException(
                $"Unsupported projection manifest schema in '{path}'.");
        }

        return manifest;
    }
}

sealed class ProjectProjection
{
    public required string Source { get; init; }
    public required string Target { get; init; }
    public string SourceRoot { get; init; } = "baseline";
    public List<string> PreserveProjectReferences { get; init; } = [];
    public List<string> SkipProjectReferences { get; init; } = [];
}

sealed class LocalProjectProjection
{
    public required string Source { get; init; }
    public required string Target { get; init; }
    public required string ProjectFile { get; init; }
    public string SolutionFolder { get; init; } = string.Empty;
}

sealed class TemplateVersionConfig
{
    public string PackageId { get; init; } = "Senparc.NCF.Template";
    public string CurrentVersion { get; set; } = "0.0.0";
    public string LastGeneratedSourceRevision { get; set; } = string.Empty;
}

sealed class ProjectionResult
{
    public required string Summary { get; set; }
    public List<string> Warnings { get; } = [];
    public List<string> Errors { get; } = [];
}

sealed class TemplateProjection
{
    private readonly ProjectionManifest _manifest;
    private readonly string _repoRoot;
    private readonly string _sourceRoot;
    private readonly string _targetRoot;
    private readonly string _targetRepositoryRoot;
    private readonly ProjectionArguments _arguments;
    private Dictionary<string, List<string>>? _sourcePackageProjects;
    private HashSet<string>? _solutionProjectPaths;

    public TemplateProjection(
        ProjectionManifest manifest,
        string repoRoot,
        string sourceRoot,
        string targetRoot,
        string targetRepositoryRoot,
        ProjectionArguments arguments)
    {
        _manifest = manifest;
        _repoRoot = repoRoot;
        _sourceRoot = sourceRoot;
        _targetRoot = targetRoot;
        _targetRepositoryRoot = targetRepositoryRoot;
        _arguments = arguments;
    }

    public ProjectionResult Plan()
    {
        var files = BuildFilePlan();
        var projects = GetProjectProjections();
        var version = ReadVersionConfig();
        var result = new ProjectionResult
        {
            Summary =
                $"Plan: {files.Count} source file(s), {projects.Count} project transform(s), " +
                $"templateVersion='{version.CurrentVersion}', source='{_sourceRoot}', target='{_targetRoot}'."
        };

        AddUnmappedProjectWarnings(result);
        AddOrphanWarnings(result, files);
        return result;
    }

    public ProjectionResult Check()
    {
        var files = BuildFilePlan();
        var projects = GetProjectProjections();
        var version = ReadVersionConfig();
        var result = new ProjectionResult
        {
            Summary =
                $"Check: comparing {files.Count} source file(s), {projects.Count} project transform(s), " +
                $"templateVersion='{version.CurrentVersion}'."
        };

        if (!Directory.Exists(_sourceRoot))
        {
            result.Errors.Add($"Source root does not exist: {_sourceRoot}");
            return result;
        }

        if (!Directory.Exists(_targetRoot))
        {
            result.Errors.Add($"Target root does not exist: {_targetRoot}");
            return result;
        }

        AddUnmappedProjectWarnings(result);
        AddOrphanWarnings(result, files);

        foreach (var file in files)
        {
            var targetPath = Path.Combine(_targetRoot, file.RelativePath);
            if (!File.Exists(targetPath))
            {
                result.Errors.Add($"Missing target file: {file.RelativePath}");
                continue;
            }

            if (!ContentsEqual(file.Content, File.ReadAllBytes(targetPath)))
            {
                result.Errors.Add($"Target differs: {file.RelativePath}");
            }
        }

        foreach (var project in projects)
        {
            var expected = BuildProjectFile(project);
            var targetPath = Path.Combine(_targetRoot, project.Target);
            if (!File.Exists(targetPath))
            {
                result.Errors.Add($"Missing target project file: {project.Target}");
                continue;
            }

            if (!ContentsEqual(expected, File.ReadAllBytes(targetPath)))
            {
                result.Errors.Add($"Target project differs: {project.Target}");
            }
        }

        var legacyMarkerPath = Path.Combine(_targetRoot, _manifest.GeneratedMarkerFile);
        if (File.Exists(legacyMarkerPath))
        {
            result.Warnings.Add(
                $"Legacy target marker should be removed: {_manifest.GeneratedMarkerFile}");
        }

        CheckTemplateProject(version, result);
        ValidateTargetReferences(result);
        CheckSolution(result);
        return result;
    }

    public ProjectionResult Generate()
    {
        LogProgress("Preparing projection plan...");
        var files = BuildFilePlan();
        var projects = GetProjectProjections();
        var versionConfig = ReadVersionConfig();
        var previousVersion = versionConfig.CurrentVersion;
        var newVersion = BumpVersion(versionConfig.CurrentVersion, _arguments.VersionBump);
        var result = new ProjectionResult
        {
            Summary =
                $"Generate: writing {files.Count} source file(s), {projects.Count} project transform(s), " +
                $"templateVersion='{newVersion}'."
        };

        if (!Directory.Exists(_sourceRoot))
        {
            result.Errors.Add($"Source root does not exist: {_sourceRoot}");
            return result;
        }

        if (!Directory.Exists(_targetRoot))
        {
            Directory.CreateDirectory(_targetRoot);
        }

        var markerRelativePath = Path.GetRelativePath(
                _targetRepositoryRoot,
                Path.Combine(_targetRoot, _manifest.GeneratedMarkerFile))
            .Replace('\\', '/');
        var targetStatus = GitStatus.GetDirtyPaths(_targetRepositoryRoot)
            .Where(path => !string.Equals(
                path.Replace('\\', '/'),
                markerRelativePath,
                StringComparison.OrdinalIgnoreCase))
            .Where(path => !IsExpectedGeneratedTargetPath(path, files, projects))
            .ToList();
        if (!_arguments.AllowDirtyTarget && targetStatus.Count > 0)
        {
            LogProgress($"Target validation stopped: {targetStatus.Count} uncommitted path(s) require review.");
            result.Errors.Add(
                "Target repository has uncommitted changes. Review them first or pass " +
                "--allow-dirty-target explicitly.");
            result.Errors.AddRange(targetStatus.Take(40).Select(path => $"dirty target: {path}"));
            return result;
        }

        string? localPackageFeed = null;
        if (_arguments.PackLocalPackages)
        {
            LogProgress("Local package generation started.");
            localPackageFeed = PackLocalPackages(result);
            if (result.Errors.Count > 0)
            {
                WriteGenerationLog(
                    previousVersion,
                    versionConfig,
                    newVersion,
                    files,
                    projects,
                    result,
                    localPackageFeed);
                return result;
            }

            LogProgress($"Local packages are ready: {localPackageFeed}");
        }

        LogProgress("Validating projection ownership and orphan files...");
        AddUnmappedProjectWarnings(result);
        AddOrphanWarnings(result, files);
        ValidateTemplateProjectExists(result);
        if (result.Errors.Count > 0)
        {
            WriteGenerationLog(
                previousVersion,
                versionConfig,
                newVersion,
                files,
                projects,
                result,
                localPackageFeed);
            return result;
        }

        LogProgress($"Writing {files.Count} source file(s)...");
        foreach (var file in files)
        {
            WriteFile(Path.Combine(_targetRoot, file.RelativePath), file.Content);
        }

        // A second pass makes a fresh target canonical when target-only project
        // metadata is merged into source-based project files.
        LogProgress($"Writing {projects.Count} transformed project file(s)...");
        for (var pass = 0; pass < 2; pass++)
        {
            foreach (var project in projects)
            {
                WriteFile(
                    Path.Combine(_targetRoot, project.Target),
                    BuildProjectFile(project));
            }
        }

        if (_arguments.Prune)
        {
            LogProgress("Pruning owned target files that are no longer in the source...");
            PruneOwnedFiles(result, files);
        }

        LogProgress("Updating projection state, template metadata, and solution...");
        RemoveLegacyTargetMarker();
        WriteProjectionState(newVersion);
        UpdateTemplateProject(versionConfig, newVersion, result);
        UpdateSolution(result);
        ValidateTargetReferences(result);
        if (result.Errors.Count > 0)
        {
            WriteGenerationLog(previousVersion, versionConfig, newVersion, files, projects, result);
            return result;
        }

        versionConfig.CurrentVersion = newVersion;
        versionConfig.LastGeneratedSourceRevision = GitStatus.GetHeadRevision(_repoRoot) ?? string.Empty;
        WriteVersionConfig(versionConfig);
        WriteGenerationLog(
            previousVersion,
            versionConfig,
            newVersion,
            files,
            projects,
            result,
            localPackageFeed);
        result.Summary += " completed successfully.";
        LogProgress("Projection completed successfully.");

        return result;
    }

    private List<PlannedFile> BuildFilePlan()
    {
        var projectPaths = _manifest.Projects
            .Select(x => x.Source.Replace('\\', '/'))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var files = Directory.Exists(_sourceRoot)
            ? Directory.GetFiles(_sourceRoot, "*", SearchOption.AllDirectories)
                .Select(path => new
                {
                    FullPath = path,
                    RelativePath = Path.GetRelativePath(_sourceRoot, path).Replace('\\', '/')
                })
                .Where(x => !ShouldIgnore(x.RelativePath))
                .Where(x => !projectPaths.Contains(x.RelativePath))
                .Select(x => new PlannedFile(x.RelativePath, File.ReadAllBytes(x.FullPath)))
                .ToList()
            : [];

        foreach (var localProject in _manifest.LocalProjects)
        {
            var localRoot = Path.Combine(_repoRoot, localProject.Source);
            if (!Directory.Exists(localRoot))
            {
                continue;
            }

            foreach (var path in Directory.GetFiles(localRoot, "*", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(localRoot, path).Replace('\\', '/');
                if (ShouldIgnore(relative))
                {
                    continue;
                }

                files.Add(new PlannedFile(
                    Path.Combine(localProject.Target, relative).Replace('\\', '/'),
                    File.ReadAllBytes(path)));
            }
        }

        return files;
    }

    private bool ShouldIgnore(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        if (MatchesAny(normalized, _manifest.ObsoleteTargetPaths))
        {
            return true;
        }
        if (normalized.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".sln", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".user", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".DS_Store", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith("Thumbs.db", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.Split('/').Any(part =>
                part is "bin" or "obj" or ".vs" or ".git" or "logs" or "SenparcTraceLog"))
        {
            return true;
        }

        return _manifest.IgnoredRelativePaths.Any(pattern =>
            PathPattern.IsMatch(normalized, pattern));
    }

    private byte[] BuildProjectFile(ProjectProjection projection)
    {
        var sourceBase = projection.SourceRoot.Equals("repository", StringComparison.OrdinalIgnoreCase)
            ? _repoRoot
            : _sourceRoot;
        var sourcePath = Path.Combine(sourceBase, projection.Source);
        var targetPath = Path.Combine(_targetRoot, projection.Target);
        var sourceDocument = XDocument.Load(sourcePath);
        var targetDocument = File.Exists(targetPath)
            ? XDocument.Load(targetPath)
            : null;

        RemoveSourceOnlyImports(sourceDocument);
        var packageReferences = ReadPackageReferences(targetDocument)
            .ToDictionary(x => x.Include, StringComparer.OrdinalIgnoreCase);
        var sourcePackageReferences = ReadPackageReferences(sourceDocument)
            .ToDictionary(x => x.Include, StringComparer.OrdinalIgnoreCase);

        var sourceProjectReferences = sourceDocument
            .Descendants("ProjectReference")
            .Where(x => x.Attribute("Include") != null)
            .ToList();

        foreach (var projectReference in sourceProjectReferences)
        {
            var include = projectReference.Attribute("Include")!.Value;
            var normalizedInclude = include.Replace('\\', '/');

            var localReference = TryGetLocalProjectReference(sourcePath, include, projection.Target);
            if (localReference != null)
            {
                projectReference.SetAttributeValue("Include", localReference);
                continue;
            }

            if (MatchesAny(normalizedInclude, projection.PreserveProjectReferences))
            {
                continue;
            }

            projectReference.Remove();
            if (MatchesAny(normalizedInclude, projection.SkipProjectReferences))
            {
                continue;
            }

            var sourceProjectPath = ResolveProjectReference(sourcePath, include);
            if (!File.Exists(sourceProjectPath))
            {
                throw new InvalidDataException(
                    $"{projection.Source}: project reference does not resolve: {include}");
            }

            var packageId = ReadPackageId(sourceProjectPath);
            if (string.IsNullOrWhiteSpace(packageId))
            {
                continue;
            }

            var packageVersion = _arguments.PackageVersionMode == "source"
                ? NormalizePackageVersion(ReadPackageVersion(sourceProjectPath))
                : packageReferences.GetValueOrDefault(packageId)?.Version
                    ?? NormalizePackageVersion(ReadPackageVersion(sourceProjectPath));

            if (string.IsNullOrWhiteSpace(packageVersion))
            {
                throw new InvalidDataException(
                    $"{projection.Source}: project reference has no package version: {include}");
            }

            packageReferences[packageId] = new PackageReference(packageId, packageVersion);
        }

        foreach (var package in sourcePackageReferences.Values)
        {
            var normalizedPackageId = NormalizeSourcePackageId(package.Include);
            var effectivePackage = package with { Include = normalizedPackageId };
            if (_arguments.PackageVersionMode == "source")
            {
                var sourcePackageVersion = FindSourcePackageVersion(normalizedPackageId);
                if (!string.IsNullOrWhiteSpace(sourcePackageVersion))
                {
                    effectivePackage = package with { Version = sourcePackageVersion };
                    effectivePackage = effectivePackage with { Include = normalizedPackageId };
                }
            }

            if (!packageReferences.ContainsKey(effectivePackage.Include)
                || _arguments.PackageVersionMode == "source")
            {
                packageReferences[effectivePackage.Include] = effectivePackage;
            }
        }

        if (_arguments.PackageVersionMode == "source")
        {
            foreach (var package in packageReferences.Values.ToList())
            {
                var normalizedPackageId = NormalizeSourcePackageId(package.Include);
                var sourcePackageVersion = FindSourcePackageVersion(normalizedPackageId);
                packageReferences.Remove(package.Include);
                if (!string.IsNullOrWhiteSpace(sourcePackageVersion))
                {
                    packageReferences[normalizedPackageId] =
                        package with
                        {
                            Include = normalizedPackageId,
                            Version = sourcePackageVersion
                        };
                }
                else
                {
                    packageReferences[normalizedPackageId] =
                        package with { Include = normalizedPackageId };
                }
            }
        }

        foreach (var package in packageReferences.Keys
                     .Where(IsObsoletePackageReference)
                     .ToList())
        {
            packageReferences.Remove(package);
        }

        ReplacePackageReferences(sourceDocument, packageReferences.Values);
        MergeTargetOnlyItems(sourceDocument, targetDocument);
        RemoveDuplicateItemEntries(sourceDocument);

        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true), leaveOpen: true))
        {
            sourceDocument.Save(writer, SaveOptions.None);
        }

        return stream.ToArray();
    }

    private static void RemoveDuplicateItemEntries(XDocument document)
    {
        // Target-only metadata can be merged into an existing source ItemGroup;
        // remove exact duplicate items before the generated project reaches MSBuild.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in document.Descendants()
                     .Where(element => element.Parent?.Name.LocalName == "ItemGroup")
                     .ToList())
        {
            var key = ElementKey(item);
            if (key == item.Name.LocalName
                || seen.Add(key))
            {
                continue;
            }

            item.Remove();
        }
    }

    private string? FindSourcePackageVersion(string packageId)
    {
        var sourceProjects = GetSourcePackageProjects();
        if (!sourceProjects.TryGetValue(packageId, out var matches))
        {
            return null;
        }

        var solutionMatches = matches.Where(path => _solutionProjectPaths!.Contains(path)).ToList();
        var candidates = solutionMatches.Count > 0 ? solutionMatches : matches;
        if (candidates.Count != 1)
        {
            throw new InvalidDataException(
                $"Multiple source projects match package {packageId}: {string.Join(", ", candidates)}");
        }

        return NormalizePackageVersion(ReadPackageVersion(candidates[0]));
    }

    private static string NormalizeSourcePackageId(string packageId) =>
        string.Equals(packageId, "Senparc.Xncf.NeuChar", StringComparison.OrdinalIgnoreCase)
            ? "Senparc.Xncf.NeuCharChat"
            : packageId;

    private static void RemoveSourceOnlyImports(XDocument document)
    {
        foreach (var import in document.Descendants("Import").ToList())
        {
            var project = import.Attribute("Project")?.Value;
            if (string.Equals(
                    Path.GetFileName((project ?? string.Empty).Replace('\\', '/')),
                    "Senparc.AI.AgentKernel.props",
                    StringComparison.OrdinalIgnoreCase))
            {
                import.Remove();
            }
        }
    }

    private string? TryGetLocalProjectReference(
        string sourceProjectPath,
        string include,
        string targetProjectPath)
    {
        var referencedSourcePath = ResolveProjectReference(sourceProjectPath, include);
        foreach (var localProject in _manifest.LocalProjects)
        {
            var localSourceProjectPath = Path.GetFullPath(Path.Combine(
                _repoRoot,
                localProject.Source,
                localProject.ProjectFile));
            if (!string.Equals(
                    referencedSourcePath,
                    localSourceProjectPath,
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var targetProjectAbsolutePath = Path.Combine(
                _targetRoot,
                localProject.Target,
                localProject.ProjectFile);
            var targetProjectDirectory = Path.GetDirectoryName(
                Path.Combine(_targetRoot, targetProjectPath))!;
            return Path.GetRelativePath(targetProjectDirectory, targetProjectAbsolutePath)
                .Replace('\\', '/');
        }

        return null;
    }

    private void ReplacePackageReferences(XDocument document, IEnumerable<PackageReference> packages)
    {
        foreach (var node in document.Descendants("PackageReference").ToList())
        {
            node.Remove();
        }

        var itemGroup = document.Root!
            .Elements("ItemGroup")
            .FirstOrDefault(group => group.Elements("ProjectReference").Any()
                || group.Elements("PackageReference").Any())
            ?? new XElement("ItemGroup");

        if (itemGroup.Parent == null)
        {
            document.Root!.Add(itemGroup);
        }

        foreach (var package in packages.OrderBy(x => x.Include, StringComparer.OrdinalIgnoreCase))
        {
            itemGroup.Add(new XElement(
                "PackageReference",
                new XAttribute("Include", package.Include),
                new XAttribute("Version", package.Version)));
        }
    }

    private static void MergeTargetOnlyItems(XDocument source, XDocument? target)
    {
        if (target?.Root == null || source.Root == null)
        {
            return;
        }

        foreach (var element in target.Root.Elements())
        {
            if (element.Name.LocalName is not ("PropertyGroup" or "ItemGroup"))
            {
                continue;
            }

            var condition = element.Attribute("Condition")?.Value ?? string.Empty;
            var sourceGroup = source.Root
                .Elements(element.Name)
                .FirstOrDefault(candidate =>
                    string.Equals(
                        candidate.Attribute("Condition")?.Value ?? string.Empty,
                        condition,
                        StringComparison.Ordinal));

            if (sourceGroup == null)
            {
                var clone = CloneTargetElement(element);
                if (clone.Elements().Any())
                {
                    source.Root.Add(clone);
                }
                continue;
            }

            foreach (var child in element.Elements().Where(IsTargetOnlyElement).ToList())
            {
                var existing = sourceGroup.Elements()
                    .FirstOrDefault(candidate =>
                        string.Equals(ElementKey(candidate), ElementKey(child), StringComparison.Ordinal));
                if (existing != null)
                {
                    existing.ReplaceWith(new XElement(child));
                }
                else
                {
                    sourceGroup.Add(new XElement(child));
                }
            }
        }
    }

    private static string ElementKey(XElement element)
    {
        var attributes = string.Join(
            "|",
            element.Attributes()
                .Where(attribute => attribute.Name.LocalName is "Condition" or "Include" or "Update" or "Remove")
                .Select(attribute => $"{attribute.Name.LocalName}={attribute.Value}"));
        return $"{element.Name.LocalName}|{attributes}";
    }

    private static bool IsTargetOnlyElement(XElement element) =>
        element.Name.LocalName is not ("PackageReference" or "ProjectReference");

    private static XElement CloneTargetElement(XElement element)
    {
        var clone = new XElement(element.Name, element.Attributes());
        foreach (var child in element.Elements().Where(IsTargetOnlyElement))
        {
            clone.Add(new XElement(child));
        }

        return clone;
    }

    private void AddUnmappedProjectWarnings(ProjectionResult result)
    {
        foreach (var project in GetProjectProjections())
        {
            var sourceBase = project.SourceRoot.Equals("repository", StringComparison.OrdinalIgnoreCase)
                ? _repoRoot
                : _sourceRoot;
            var sourcePath = Path.Combine(sourceBase, project.Source);
            if (!File.Exists(sourcePath))
            {
                result.Errors.Add($"Missing source project: {project.Source}");
                continue;
            }

            var document = XDocument.Load(sourcePath);
            foreach (var reference in document.Descendants("ProjectReference"))
            {
                var include = reference.Attribute("Include")?.Value;
                if (string.IsNullOrWhiteSpace(include)
                    || MatchesAny(include.Replace('\\', '/'), project.PreserveProjectReferences)
                    || MatchesAny(include.Replace('\\', '/'), project.SkipProjectReferences))
                {
                    continue;
                }

                var referencedPath = ResolveProjectReference(sourcePath, include);
                if (!File.Exists(referencedPath))
                {
                    result.Errors.Add(
                        $"{project.Source}: project reference does not resolve: {include}");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(ReadPackageId(referencedPath)))
                {
                    result.Warnings.Add(
                        $"{project.Source}: project reference has no package identity: {include}");
                }
            }
        }
    }

    private List<ProjectProjection> GetProjectProjections()
    {
        var projects = _manifest.Projects.ToList();
        projects.AddRange(_manifest.LocalProjects.Select(localProject => new ProjectProjection
        {
            Source = Path.Combine(localProject.Source, localProject.ProjectFile),
            Target = Path.Combine(localProject.Target, localProject.ProjectFile),
            SourceRoot = "repository"
        }));
        return projects;
    }

    private TemplateVersionConfig ReadVersionConfig()
    {
        var path = ResolveRepositoryPath(_manifest.VersionConfigPath);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Template version configuration was not found.", path);
        }

        var config = JsonSerializer.Deserialize<TemplateVersionConfig>(
            File.ReadAllText(path),
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip
            });

        if (config == null || string.IsNullOrWhiteSpace(config.CurrentVersion))
        {
            throw new InvalidDataException($"Invalid template version configuration: {path}");
        }

        return config;
    }

    private static string BumpVersion(string currentVersion, string bump)
    {
        if (bump == "none")
        {
            return currentVersion;
        }

        if (!Version.TryParse(currentVersion, out var parsed))
        {
            throw new InvalidDataException(
                $"Version bump requires a stable numeric version, received '{currentVersion}'.");
        }

        return bump switch
        {
            "patch" => $"{parsed.Major}.{parsed.Minor}.{parsed.Build + 1}",
            "minor" => $"{parsed.Major}.{parsed.Minor + 1}.0",
            "major" => $"{parsed.Major + 1}.0.0",
            _ => throw new InvalidOperationException($"Unsupported version bump '{bump}'.")
        };
    }

    private void CheckTemplateProject(TemplateVersionConfig version, ProjectionResult result)
    {
        if (!ValidateTemplateProjectExists(result))
        {
            return;
        }

        var path = Path.Combine(_targetRepositoryRoot, _manifest.TemplateProjectPath);
        var expected = BuildTemplateProjectFile(version.CurrentVersion);
        if (!ContentsEqual(expected, File.ReadAllBytes(path)))
        {
            result.Errors.Add($"Template project version or metadata differs: {_manifest.TemplateProjectPath}");
        }
    }

    private bool ValidateTemplateProjectExists(ProjectionResult result)
    {
        if (string.IsNullOrWhiteSpace(_manifest.TemplateProjectPath))
        {
            return false;
        }

        var path = Path.Combine(_targetRepositoryRoot, _manifest.TemplateProjectPath);
        if (File.Exists(path))
        {
            return true;
        }

        result.Errors.Add(
            $"Template packaging project is missing: {path}. Restore the complete NCF checkout, " +
            "or set templateProjectPath to an empty string for backend-only projection.");
        return false;
    }

    private void UpdateTemplateProject(
        TemplateVersionConfig version,
        string newVersion,
        ProjectionResult result)
    {
        if (!ValidateTemplateProjectExists(result))
        {
            return;
        }

        var path = Path.Combine(_targetRepositoryRoot, _manifest.TemplateProjectPath);
        WriteFile(path, BuildTemplateProjectFile(newVersion, path));
    }

    private string? PackLocalPackages(ProjectionResult result)
    {
        if (_arguments.PackageVersionMode != "source")
        {
            result.Errors.Add(
                "--pack-local-packages requires --package-version-mode source.");
            return null;
        }

        var feedPath = ResolveRepositoryPath(_manifest.LocalPackageFeedPath);
        Directory.CreateDirectory(feedPath);
        ClearLocalPackageFeed(feedPath);
        var solutionPath = Path.Combine(_repoRoot, "src", "NcfPackageSources.sln");
        if (!File.Exists(solutionPath))
        {
            result.Errors.Add($"Source package solution was not found: {solutionPath}");
            return null;
        }

        var restore = RunProcess(
            "dotnet",
            new[]
            {
                "restore",
                solutionPath,
                "-p:Configuration=Release",
                "--force",
                "--no-cache",
                "--ignore-failed-sources"
            },
            _repoRoot,
            "Restoring source solution packages");
        if (restore.ExitCode != 0)
        {
            var restoreDetails = string.Join(
                Environment.NewLine,
                new[] { restore.Error, restore.Output }
                    .Where(text => !string.IsNullOrWhiteSpace(text)));
            result.Errors.Add($"Local package restore failed:{Environment.NewLine}{restoreDetails}");
            return null;
        }

        var output = RunProcess(
            "dotnet",
            new[]
            {
                "build",
                solutionPath,
                "--configuration",
                "Release",
                "--no-restore",
                "-m:1",
                "-p:CompressionEnabled=false"
            },
            _repoRoot,
            "Building source solution and producing local packages");
        if (output.ExitCode != 0)
        {
            var buildDetails = string.Join(
                Environment.NewLine,
                new[] { output.Error, output.Output }
                    .Where(text => !string.IsNullOrWhiteSpace(text)));
            result.Errors.Add($"Local package generation failed:{Environment.NewLine}{buildDetails}");
            return null;
        }

        CopyBuildOutputPackagesToLocalFeed(feedPath);
        EnsureReferencedPackagesInLocalFeed(feedPath, result);
        return feedPath;
    }

    private bool IsExpectedGeneratedTargetPath(
        string repositoryRelativePath,
        IReadOnlyCollection<PlannedFile> files,
        IReadOnlyCollection<ProjectProjection> projects)
    {
        var normalizedPath = repositoryRelativePath.Replace('\\', '/');
        foreach (var file in files)
        {
            var targetPath = Path.GetRelativePath(
                    _targetRepositoryRoot,
                    Path.Combine(_targetRoot, file.RelativePath))
                .Replace('\\', '/');
            if (string.Equals(targetPath, normalizedPath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(_targetRoot, file.RelativePath))
                && ContentsEqual(
                    file.Content,
                    File.ReadAllBytes(Path.Combine(_targetRoot, file.RelativePath))))
            {
                return true;
            }
        }

        foreach (var project in projects)
        {
            var targetPath = Path.GetRelativePath(
                    _targetRepositoryRoot,
                    Path.Combine(_targetRoot, project.Target))
                .Replace('\\', '/');
            if (string.Equals(targetPath, normalizedPath, StringComparison.OrdinalIgnoreCase)
                && File.Exists(Path.Combine(_targetRoot, project.Target))
                && ContentsEqual(
                    BuildProjectFile(project),
                    File.ReadAllBytes(Path.Combine(_targetRoot, project.Target))))
            {
                return true;
            }
        }

        return false;
    }

    private void CopyBuildOutputPackagesToLocalFeed(string feedPath)
    {
        var buildOutput = Path.Combine(_repoRoot, "src", "BuildOutPut");
        if (!Directory.Exists(buildOutput))
        {
            return;
        }

        foreach (var package in Directory.GetFiles(buildOutput, "*.nupkg", SearchOption.TopDirectoryOnly))
        {
            File.Copy(
                package,
                Path.Combine(feedPath, Path.GetFileName(package)),
                overwrite: true);
        }
    }

    private static void ClearLocalPackageFeed(string feedPath)
    {
        foreach (var packagePath in Directory.GetFiles(feedPath, "*.nupkg", SearchOption.TopDirectoryOnly)
                     .Concat(Directory.GetFiles(feedPath, "*.snupkg", SearchOption.TopDirectoryOnly)))
        {
            File.Delete(packagePath);
        }
    }

    private void EnsureReferencedPackagesInLocalFeed(
        string feedPath,
        ProjectionResult result)
    {
        var referencedPackages = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var project in GetProjectProjections())
        {
            var generated = BuildProjectFile(project);
            using var stream = new MemoryStream(generated);
            var document = XDocument.Load(stream);
            foreach (var package in ReadPackageReferences(document))
            {
                if (!IsObsoletePackageReference(package.Include)
                    && (package.Include.StartsWith("Senparc.Ncf.", StringComparison.OrdinalIgnoreCase)
                        || package.Include.StartsWith("Senparc.Xncf.", StringComparison.OrdinalIgnoreCase)))
                {
                    referencedPackages[package.Include] = package.Version;
                }
            }
        }

        var builtPackageRoot = Path.Combine(_repoRoot, "src", "BuildOutPut");
        foreach (var package in referencedPackages)
        {
            var packageFileName =
                $"{package.Key}.{NormalizePackageVersion(package.Value)}.nupkg";
            var feedPackagePath = Path.Combine(feedPath, packageFileName);
            if (File.Exists(feedPackagePath))
            {
                continue;
            }

            var builtPackagePath = Path.Combine(builtPackageRoot, packageFileName);
            if (!File.Exists(builtPackagePath))
            {
                result.Errors.Add(
                    $"The Release build did not produce local package {package.Key} {package.Value}.");
                continue;
            }

            File.Copy(builtPackagePath, feedPackagePath, overwrite: true);
        }
    }

    private bool IsObsoletePackageReference(string packageId) =>
        _manifest.ObsoletePackageReferences.Any(obsolete =>
            string.Equals(obsolete, packageId, StringComparison.OrdinalIgnoreCase));

    private static string? NormalizePackageVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        var separator = version.IndexOf('-');
        var numericPart = separator >= 0 ? version[..separator] : version;
        var suffix = separator >= 0 ? version[separator..] : string.Empty;
        var pieces = numericPart.Split('.');
        while (pieces.Length > 3 && pieces[^1] == "0")
        {
            pieces = pieces[..^1];
        }

        return string.Join('.', pieces) + suffix;
    }

    private Dictionary<string, List<string>> GetSourcePackageProjects()
    {
        if (_sourcePackageProjects != null)
        {
            return _sourcePackageProjects;
        }

        var sourceRoot = Path.Combine(_repoRoot, "src");
        var solutionPath = Path.Combine(sourceRoot, "NcfPackageSources.sln");
        _solutionProjectPaths = File.ReadLines(solutionPath)
            .Select(line => Regex.Match(line, "^Project\\([^\\r\\n]*?\\)\\s*=\\s*\"[^\"]*\",\\s*\"([^\"]+\\.csproj)\"", RegexOptions.IgnoreCase))
            .Where(match => match.Success)
            .Select(match => Path.GetFullPath(Path.Combine(
                sourceRoot,
                match.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar))))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        _sourcePackageProjects = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var projectPath in Directory.GetFiles(
                     sourceRoot,
                     "*.csproj",
                     SearchOption.AllDirectories))
        {
            if (projectPath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || projectPath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var document = XDocument.Load(projectPath);
            var projectName = Path.GetFileNameWithoutExtension(projectPath);
            if (projectName.StartsWith("[", StringComparison.Ordinal)
                && projectName.Contains(']'))
            {
                projectName = projectName[(projectName.IndexOf(']') + 1)..];
            }

            var aliases = new[]
            {
                document.Descendants("PackageId").FirstOrDefault()?.Value.Trim(),
                document.Descendants("AssemblyName").FirstOrDefault()?.Value.Trim(),
                projectName
            };
            foreach (var alias in aliases.OfType<string>()
                         .Where(alias => !string.IsNullOrWhiteSpace(alias))
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!_sourcePackageProjects.TryGetValue(alias, out var projects))
                {
                    projects = [];
                    _sourcePackageProjects.Add(alias, projects);
                }

                projects.Add(projectPath);
            }
        }

        return _sourcePackageProjects;
    }

    private byte[] BuildTemplateProjectFile(string version, string? existingPath = null)
    {
        var path = existingPath ?? Path.Combine(_targetRepositoryRoot, _manifest.TemplateProjectPath);
        var document = XDocument.Load(path);
        var packageVersion = document.Descendants("PackageVersion").FirstOrDefault();
        if (packageVersion == null)
        {
            throw new InvalidDataException($"PackageVersion was not found in template project: {path}");
        }

        packageVersion.Value = version;
        var exclusions = _manifest.IgnoredRelativePaths
            .Concat(_manifest.ObsoleteTargetPaths)
            .Select(pattern => Path.GetRelativePath(Path.GetDirectoryName(path)!, _targetRoot)
                .Replace('\\', '/') + "/" + pattern)
            .ToList();
        if (exclusions.Count > 0)
        {
            var group = document.Root!.Elements("ItemGroup")
                .FirstOrDefault(element => element.Attribute("Label")?.Value == "ProjectionExclusions");
            if (group == null)
            {
                group = new XElement("ItemGroup", new XAttribute("Label", "ProjectionExclusions"));
                document.Root.Add(group);
            }

            group.ReplaceNodes(new XElement("Content", new XAttribute("Remove", string.Join(';', exclusions))));
        }
        using var stream = new MemoryStream();
        using (var writer = new StreamWriter(
                   stream,
                   new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
                   leaveOpen: true))
        {
            document.Save(writer, SaveOptions.None);
        }

        return stream.ToArray();
    }

    private void UpdateSolution(ProjectionResult result)
    {
        if (!string.IsNullOrWhiteSpace(_manifest.SourceSolutionPath))
        {
            WriteFile(
                Path.Combine(_targetRepositoryRoot, _manifest.SolutionPath),
                BuildSolutionFile());
            return;
        }

        if (_manifest.LocalProjects.Count == 0)
        {
            return;
        }

        UpdateLocalProjects(result);
    }

    private byte[] BuildSolutionFile()
    {
        var sourceSolution = Path.Combine(_sourceRoot, _manifest.SourceSolutionPath);
        var targetSolution = Path.Combine(_targetRepositoryRoot, _manifest.SolutionPath);
        var projections = GetProjectProjections().ToDictionary(
            project => Path.GetFullPath(Path.Combine(
                project.SourceRoot.Equals("repository", StringComparison.OrdinalIgnoreCase) ? _repoRoot : _sourceRoot,
                project.Source)),
            project => Path.GetFullPath(Path.Combine(_targetRoot, project.Target)),
            StringComparer.OrdinalIgnoreCase);
        var removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var includedProjects = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var text = Regex.Replace(
            File.ReadAllText(sourceSolution),
            """^Project\("(?<type>[^"]+)"\) = "(?<name>[^"]+)", "(?<path>[^"]+)", "(?<id>[^"]+)"\r?\n.*?^EndProject[^\S\r\n]*(?:\r?\n|$)""",
            match =>
            {
                if (match.Groups["type"].Value.Equals(
                        "{2150E333-8FDC-42A3-9474-1A3956D46DE8}", StringComparison.OrdinalIgnoreCase))
                {
                    return match.Value;
                }

                var sourceProject = ResolveProjectReference(sourceSolution, match.Groups["path"].Value);
                if (!projections.TryGetValue(sourceProject, out var targetProject))
                {
                    removedIds.Add(match.Groups["id"].Value);
                    return string.Empty;
                }

                var relative = Path.GetRelativePath(Path.GetDirectoryName(targetSolution)!, targetProject)
                    .Replace('/', '\\');
                includedProjects.Add(targetProject);
                return match.Value.Replace(
                    $"\"{match.Groups["path"].Value}\"", $"\"{relative}\"", StringComparison.Ordinal);
            },
            RegexOptions.Multiline | RegexOptions.Singleline);
        text = string.Join('\n', text.Split('\n')
            .Where(line => !removedIds.Any(id => line.Contains(id, StringComparison.OrdinalIgnoreCase))));
        var configurations = new StringBuilder();
        var nestedProjects = new StringBuilder();
        foreach (var project in GetProjectProjections())
        {
            var targetProject = Path.GetFullPath(Path.Combine(_targetRoot, project.Target));
            if (!includedProjects.Add(targetProject))
            {
                continue;
            }

            var relative = Path.GetRelativePath(Path.GetDirectoryName(targetSolution)!, targetProject)
                .Replace('/', '\\');
            var id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(relative))[..16])
                .ToString("B").ToUpperInvariant();
            var entry = $"Project(\"{{9A19103F-16F7-4668-BE54-9A1E7A4F7556}}\") = " +
                $"\"{Path.GetFileNameWithoutExtension(targetProject)}\", \"{relative}\", \"{id}\"\nEndProject\n";
            var localProject = _manifest.LocalProjects.FirstOrDefault(local =>
                Path.GetFullPath(Path.Combine(_targetRoot, local.Target, local.ProjectFile)) == targetProject);
            if (!string.IsNullOrWhiteSpace(localProject?.SolutionFolder))
            {
                var folderName = localProject.SolutionFolder;
                var folder = Regex.Match(text,
                    "^Project\\(\"\\{2150E333-8FDC-42A3-9474-1A3956D46DE8\\}\"\\) = \"" +
                    Regex.Escape(folderName) + "\", \"[^\"]+\", \"(?<id>[^\"]+)\"",
                    RegexOptions.Multiline | RegexOptions.IgnoreCase);
                var folderId = folder.Success ? folder.Groups["id"].Value
                    : new Guid(SHA256.HashData(Encoding.UTF8.GetBytes("folder:" + folderName))[..16])
                        .ToString("B").ToUpperInvariant();
                if (!folder.Success)
                {
                    entry = $"Project(\"{{2150E333-8FDC-42A3-9474-1A3956D46DE8}}\") = " +
                        $"\"{folderName}\", \"{folderName}\", \"{folderId}\"\nEndProject\n" + entry;
                }

                nestedProjects.AppendLine($"\t\t{id} = {folderId}");
            }

            text = Regex.Replace(text, "^Global\\r?$", _ => entry + "Global", RegexOptions.Multiline);
            foreach (var configuration in new[] { "Debug", "Release" })
            {
                configurations.AppendLine($"\t\t{id}.{configuration}|Any CPU.ActiveCfg = {configuration}|Any CPU");
                configurations.AppendLine($"\t\t{id}.{configuration}|Any CPU.Build.0 = {configuration}|Any CPU");
            }
        }

        text = Regex.Replace(text,
            @"(^[^\S\r\n]*GlobalSection\(ProjectConfigurationPlatforms\) = postSolution\r?\n)",
            match => match.Value + configurations,
            RegexOptions.Multiline);
        if (nestedProjects.Length > 0)
        {
            if (text.Contains("GlobalSection(NestedProjects)", StringComparison.Ordinal))
            {
                text = Regex.Replace(text, @"(^[^\S\r\n]*GlobalSection\(NestedProjects\) = preSolution\r?\n)",
                    match => match.Value + nestedProjects, RegexOptions.Multiline);
            }
            else
            {
                text = Regex.Replace(text, "^EndGlobal\\r?$",
                    _ => "\tGlobalSection(NestedProjects) = preSolution\n" + nestedProjects +
                        "\tEndGlobalSection\nEndGlobal", RegexOptions.Multiline);
            }
        }
        return Encoding.UTF8.GetBytes(text);
    }

    private void CheckSolution(ProjectionResult result)
    {
        if (string.IsNullOrWhiteSpace(_manifest.SourceSolutionPath))
        {
            return;
        }

        var path = Path.Combine(_targetRepositoryRoot, _manifest.SolutionPath);
        if (!File.Exists(path) || !ContentsEqual(BuildSolutionFile(), File.ReadAllBytes(path)))
        {
            result.Errors.Add($"Target solution differs: {_manifest.SolutionPath}");
        }
    }

    private void ValidateTargetReferences(ProjectionResult result)
    {
        foreach (var path in Directory.GetFiles(_targetRoot, "*.csproj", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_targetRoot, path).Replace('\\', '/');
            if (relative.Split('/').Any(part => part is "bin" or "obj" or ".git")
                || MatchesAny(relative, _manifest.IgnoredRelativePaths))
            {
                continue;
            }

            foreach (var reference in XDocument.Load(path).Descendants("ProjectReference"))
            {
                var include = reference.Attribute("Include")?.Value;
                if (string.IsNullOrWhiteSpace(include))
                {
                    continue;
                }

                var referencedPath = ResolveProjectReference(path, include);
                var targetRelative = Path.GetRelativePath(_targetRoot, referencedPath);
                if (Path.IsPathRooted(targetRelative) || targetRelative == ".."
                    || targetRelative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                    || !File.Exists(referencedPath))
                {
                    result.Errors.Add($"{relative}: template project reference is missing or outside the backend: {include}");
                }
            }
        }

        var solutionPath = Path.Combine(_targetRepositoryRoot, _manifest.SolutionPath);
        if (!File.Exists(solutionPath))
        {
            if (!string.IsNullOrWhiteSpace(_manifest.SourceSolutionPath))
            {
                result.Errors.Add($"Target solution is missing: {solutionPath}");
            }
            return;
        }

        foreach (Match match in Regex.Matches(File.ReadAllText(solutionPath),
                     "^Project\\([^\\r\\n]*?\\)\\s*=\\s*\"[^\"]*\",\\s*\"([^\"]+\\.csproj)\"",
                     RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            var projectPath = ResolveProjectReference(solutionPath, match.Groups[1].Value);
            var relative = Path.GetRelativePath(_targetRoot, projectPath);
            if (Path.IsPathRooted(relative) || relative == ".."
                || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                || !File.Exists(projectPath))
            {
                result.Errors.Add($"Solution project is missing or outside the backend: {match.Groups[1].Value}");
            }
        }
    }

    private void UpdateLocalProjects(ProjectionResult result)
    {
        var solutionPath = Path.Combine(_targetRepositoryRoot, _manifest.SolutionPath);
        if (!File.Exists(solutionPath))
        {
            result.Errors.Add($"Solution file is missing for local projects: {solutionPath}");
            return;
        }

        var solutionDirectory = Path.GetDirectoryName(solutionPath)!;
        var solutionText = File.ReadAllText(solutionPath);

        foreach (var localProject in _manifest.LocalProjects)
        {
            var projectPath = Path.GetFullPath(Path.Combine(
                _targetRoot,
                localProject.Target,
                localProject.ProjectFile));
            if (!File.Exists(projectPath))
            {
                result.Errors.Add($"Local project was not generated: {projectPath}");
                continue;
            }

            var solutionRelativePath = Path.GetRelativePath(solutionDirectory, projectPath)
                .Replace('\\', '/');
            if (solutionText.Replace('\\', '/').Contains(solutionRelativePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var arguments = new List<string>
            {
                "sln",
                solutionPath,
                "add",
                projectPath
            };
            if (!string.IsNullOrWhiteSpace(localProject.SolutionFolder))
            {
                arguments.Add("--solution-folder");
                arguments.Add(localProject.SolutionFolder);
            }

            var output = RunProcess(
                "dotnet",
                arguments,
                _targetRepositoryRoot,
                $"Adding {localProject.ProjectFile} to target solution");
            if (output.ExitCode != 0)
            {
                result.Errors.Add(
                    $"Failed to add local project to solution: {solutionRelativePath}. {output.Error}");
            }
            else
            {
                solutionText = File.ReadAllText(solutionPath);
            }
        }
    }

    private void WriteVersionConfig(TemplateVersionConfig version)
    {
        var path = ResolveRepositoryPath(_manifest.VersionConfigPath);
        WriteFile(
            path,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(version, new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }) + Environment.NewLine));
    }

    private void WriteGenerationLog(
        string previousVersion,
        TemplateVersionConfig version,
        string newVersion,
        List<PlannedFile> files,
        List<ProjectProjection> projects,
        ProjectionResult result,
        string? localPackageFeed = null)
    {
        var directory = ResolveRepositoryPath(_manifest.LogDirectory);
        Directory.CreateDirectory(directory);
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmsszzz")
            .Replace(":", string.Empty, StringComparison.Ordinal);
        var path = Path.Combine(directory, $"template-projection-{stamp}-v{newVersion}.json");
        var log = new
        {
            result = result.Errors.Count == 0 ? "success" : "failed",
            generatedAt = DateTimeOffset.Now.ToString("O"),
            packageId = version.PackageId,
            previousVersion,
            newVersion,
            versionBump = _arguments.VersionBump,
            packageVersionMode = _arguments.PackageVersionMode,
            localPackageFeed,
            sourceRevision = GitStatus.GetHeadRevision(_repoRoot),
            targetRevision = GitStatus.GetHeadRevision(_targetRepositoryRoot),
            targetDirtyPaths = GitStatus.GetDirtyPaths(_targetRepositoryRoot),
            targetRepositoryRoot = _targetRepositoryRoot,
            targetRoot = _targetRoot,
            sourceFiles = files.Count,
            projectTransforms = projects.Select(project => project.Target).ToList(),
            localProjects = _manifest.LocalProjects.Select(project => new
            {
                project.Source,
                project.Target,
                project.ProjectFile,
                project.SolutionFolder
            }).ToList(),
            warnings = result.Warnings,
            errors = result.Errors
        };
        WriteFile(
            path,
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(log, new JsonSerializerOptions
            {
                WriteIndented = true
            }) + Environment.NewLine));
    }

    private static ProcessResult RunProcess(
        string fileName,
        IEnumerable<string> arguments,
        string workingDirectory,
        string operation)
    {
        var stopwatch = Stopwatch.StartNew();
        LogProgress($"{operation} started...");
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Unable to start process '{fileName}'.");
        var output = new StringBuilder();
        var error = new StringBuilder();
        var outputTask = ReadProcessStreamAsync(process.StandardOutput, output, isError: false);
        var errorTask = ReadProcessStreamAsync(process.StandardError, error, isError: true);

        process.WaitForExit();
        Task.WaitAll(outputTask, errorTask);
        stopwatch.Stop();
        LogProgress(
            $"{operation} finished with exit code {process.ExitCode} " +
            $"in {stopwatch.Elapsed:hh\\:mm\\:ss}.");
        return new ProcessResult(process.ExitCode, output.ToString(), error.ToString());
    }

    private static async Task ReadProcessStreamAsync(
        StreamReader reader,
        StringBuilder buffer,
        bool isError)
    {
        while (await reader.ReadLineAsync().ConfigureAwait(false) is { } line)
        {
            buffer.AppendLine(line);
            if (isError || IsKeyProcessLine(line))
            {
                LogProgress(line, isError);
            }
        }
    }

    private static bool IsKeyProcessLine(string line) =>
        line.Contains(" -> ", StringComparison.Ordinal)
        || line.Contains("Restored", StringComparison.OrdinalIgnoreCase)
        || line.Contains("restore", StringComparison.OrdinalIgnoreCase)
        || line.Contains("还原", StringComparison.Ordinal)
        || line.Contains("已成功", StringComparison.Ordinal)
        || line.Contains("warning", StringComparison.OrdinalIgnoreCase)
        || line.Contains("error", StringComparison.OrdinalIgnoreCase)
        || line.Contains("警告", StringComparison.Ordinal)
        || line.Contains("错误", StringComparison.Ordinal);

    private static void LogProgress(string message, bool isError = false)
    {
        var prefix = $"[{DateTime.Now:HH:mm:ss}]";
        if (isError)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
        }

        Console.WriteLine($"{prefix} {message}");
        if (isError)
        {
            Console.ResetColor();
        }
    }

    private sealed record ProcessResult(int ExitCode, string Output, string Error);

    private string ResolveRepositoryPath(string relativePath) =>
        Path.IsPathRooted(relativePath)
            ? Path.GetFullPath(relativePath)
            : Path.GetFullPath(Path.Combine(_repoRoot, relativePath));

    private void AddOrphanWarnings(ProjectionResult result, List<PlannedFile> files)
    {
        if (!Directory.Exists(_targetRoot) || !GetOwnedPrefixes().Any())
        {
            return;
        }

        var expected = files
            .Select(x => x.RelativePath)
            .Concat(GetProjectProjections().Select(x => x.Target))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var orphanPaths = new List<string>();

        foreach (var path in Directory.GetFiles(_targetRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_targetRoot, path).Replace('\\', '/');
            if (expected.Contains(relative)
                || !IsOwned(relative)
                || ShouldIgnoreForOwnership(relative))
            {
                continue;
            }

            orphanPaths.Add(relative);
        }

        if (orphanPaths.Count > 0)
        {
            result.Warnings.Add(
                $"Detected {orphanPaths.Count} owned target file(s) absent from source; " +
                "they are removed by generate unless --no-prune is used.");
            result.Warnings.AddRange(
                orphanPaths.Take(20).Select(path => $"owned target orphan: {path}"));
        }
    }

    private void PruneOwnedFiles(ProjectionResult result, List<PlannedFile> files)
    {
        var expected = files
            .Select(x => x.RelativePath)
            .Concat(GetProjectProjections().Select(x => x.Target))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var path in Directory.GetFiles(_targetRoot, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(_targetRoot, path).Replace('\\', '/');
            if (expected.Contains(relative) || !IsOwned(relative) || ShouldIgnoreForOwnership(relative))
            {
                continue;
            }

            if (GitStatus.IsDirty(_targetRoot, relative))
            {
                result.Warnings.Add($"Skipped dirty orphan: {relative}");
                continue;
            }

            File.Delete(path);
            result.Warnings.Add($"Deleted orphan: {relative}");
        }
    }

    private bool IsOwned(string relativePath) =>
        GetOwnedPrefixes().Any(prefix =>
            relativePath.StartsWith(prefix.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase));

    private IEnumerable<string> GetOwnedPrefixes() =>
        _manifest.OwnedPrefixes
            .Concat(_manifest.LocalProjects.Select(project => project.Target.TrimEnd('/') + "/"));

    private bool ShouldIgnoreForOwnership(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        if (MatchesAny(normalized, _manifest.ObsoleteTargetPaths))
        {
            return false;
        }
        if (_manifest.PreservedTargetPaths.Any(pattern =>
                PathPattern.IsMatch(normalized, pattern)))
        {
            return true;
        }

        if (normalized.EndsWith(".user", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".DS_Store", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith("Thumbs.db", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".Development.config", StringComparison.OrdinalIgnoreCase)
            || normalized.EndsWith(".Development.json", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (normalized.Split('/').Any(part =>
                part is "bin" or "obj" or ".vs" or ".git" or "logs" or "SenparcTraceLog"))
        {
            return true;
        }

        return _manifest.IgnoredRelativePaths.Any(pattern =>
            PathPattern.IsMatch(normalized, pattern));
    }

    private void RemoveLegacyTargetMarker()
    {
        var path = Path.Combine(_targetRoot, _manifest.GeneratedMarkerFile);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private void WriteProjectionState(string templateVersion)
    {
        var directory = ResolveRepositoryPath(_manifest.StateDirectory);
        Directory.CreateDirectory(directory);
        var state = new
        {
            toolVersion = ProjectionToolInfo.ToolVersion,
            schemaVersion = _manifest.SchemaVersion,
            generatedAtUtc = DateTime.UtcNow.ToString("O"),
            sourceRoot = Path.GetRelativePath(_repoRoot, _sourceRoot),
            targetRoot = Path.GetRelativePath(_repoRoot, _targetRoot),
            sourceRevision = GitStatus.GetHeadRevision(_repoRoot),
            targetRevision = GitStatus.GetHeadRevision(_targetRepositoryRoot),
            targetDirtyPaths = GitStatus.GetDirtyPaths(_targetRepositoryRoot),
            templateVersion
        };
        WriteFile(
            Path.Combine(directory, _manifest.StateFileName),
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(state, new JsonSerializerOptions
            {
                WriteIndented = true
            }) + Environment.NewLine));
    }

    private static bool MatchesAny(string value, IEnumerable<string> patterns) =>
        patterns.Any(pattern => PathPattern.IsMatch(value, pattern));

    private static string ResolveProjectReference(string sourceProjectPath, string include)
    {
        var baseDirectory = Path.GetDirectoryName(sourceProjectPath)!;
        var normalizedInclude = include
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(baseDirectory, normalizedInclude));
    }

    private static string? ReadPackageId(string projectPath)
    {
        var document = XDocument.Load(projectPath);
        var assemblyName = document.Descendants("AssemblyName").FirstOrDefault()?.Value.Trim();
        if (!string.IsNullOrWhiteSpace(assemblyName))
        {
            return assemblyName;
        }

        var name = Path.GetFileNameWithoutExtension(projectPath);
        return name.StartsWith("[", StringComparison.Ordinal)
            ? name[(name.IndexOf(']') + 1)..]
            : name;
    }

    private static string? ReadPackageVersion(string projectPath)
    {
        var document = XDocument.Load(projectPath);
        return document.Descendants("PackageVersion").FirstOrDefault()?.Value.Trim()
            ?? document.Descendants("Version").FirstOrDefault()?.Value.Trim();
    }

    private static List<PackageReference> ReadPackageReferences(XDocument? document)
    {
        if (document == null)
        {
            return [];
        }

        return document.Descendants("PackageReference")
            .Select(node => new PackageReference(
                node.Attribute("Include")?.Value.Trim() ?? string.Empty,
                node.Attribute("Version")?.Value.Trim()
                    ?? node.Element("Version")?.Value.Trim()
                    ?? string.Empty))
            .Where(x => x.Include.Length > 0 && x.Version.Length > 0)
            .ToList();
    }

    private static bool ContentsEqual(byte[] expected, byte[] actual) =>
        expected.AsSpan().SequenceEqual(actual);

    private static void WriteFile(string path, byte[] content)
    {
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);

        if (File.Exists(path) && ContentsEqual(content, File.ReadAllBytes(path)))
        {
            return;
        }

        File.WriteAllBytes(path, content);
    }

    private sealed record PlannedFile(string RelativePath, byte[] Content);
    private sealed record PackageReference(string Include, string Version);
}

static class PathPattern
{
    public static bool IsMatch(string value, string pattern)
    {
        var normalizedValue = value.Replace('\\', '/');
        var normalizedPattern = pattern.Replace('\\', '/');
        if (!normalizedPattern.Contains('*', StringComparison.Ordinal))
        {
            return string.Equals(normalizedValue, normalizedPattern, StringComparison.OrdinalIgnoreCase);
        }

        var expression = "^" + Regex.Escape(normalizedPattern)
            .Replace("\\*\\*/", "(?:.*/)?", StringComparison.Ordinal)
            .Replace("\\*", ".*", StringComparison.Ordinal) + "$";
        return Regex.IsMatch(normalizedValue, expression, RegexOptions.IgnoreCase);
    }
}

static class GitStatus
{
    public static List<string> GetDirtyPaths(string path)
    {
        var root = FindGitRoot(path);
        if (root == null)
        {
            return [];
        }

        var relativePath = Path.GetRelativePath(root, path);
        var output = RunGit(root, $"status --porcelain -- \"{relativePath}\"");
        return output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Length > 3 ? line[3..].Trim() : line.Trim())
            .ToList();
    }

    public static bool IsDirty(string path, string relativePath)
    {
        var root = FindGitRoot(path);
        if (root == null)
        {
            return false;
        }

        var relativeTarget = Path.Combine(Path.GetRelativePath(root, path), relativePath);
        return !string.IsNullOrWhiteSpace(RunGit(root, $"status --porcelain -- \"{relativeTarget}\""));
    }

    public static string? GetHeadRevision(string path)
    {
        var root = FindGitRoot(path);
        return root == null ? null : RunGit(root, "rev-parse HEAD").Trim();
    }

    private static string? FindGitRoot(string path)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(path));
        while (directory != null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static string RunGit(string workingDirectory, string arguments)
    {
        var process = Process.Start(new ProcessStartInfo
        {
            FileName = "git",
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        });

        if (process == null)
        {
            return string.Empty;
        }

        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? output : string.Empty;
    }
}

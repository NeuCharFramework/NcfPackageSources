/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfDevelopmentWorkspaceServiceTests.cs
    File description: Related implementation.

    Created by: Senparc - 20260814

----------------------------------------------------------------*/

using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Shared.Abstractions.Looping;
using Senparc.Xncf.XncfBuilder.Domain.Services.Workspace;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Tests.Functions
{
    [TestClass]
    public class XncfDevelopmentWorkspaceServiceTests
    {
        [TestMethod]
        public async Task CreateSnapshotAsync_ShouldExcludeSecretsAndBuildArtifacts()
        {
            var layout = CreateLayout();
            var jobId = "test-" + Guid.NewGuid().ToString("N");
            try
            {
                var snapshot = await XncfDevelopmentWorkspaceService.CreateSnapshotAsync(layout.SolutionPath, jobId);
                Assert.IsTrue(File.Exists(snapshot.WorkspaceSolutionFilePath));
                Assert.IsTrue(File.Exists(Path.Combine(snapshot.WorkspaceRootPath, "Senparc.Web", "Program.cs")));
                Assert.IsTrue(File.Exists(Path.Combine(snapshot.WorkspaceRootPath, layout.ModuleName, "Domain", "Sample.cs")));
                Assert.IsFalse(File.Exists(Path.Combine(snapshot.WorkspaceRootPath, "Senparc.Web", "appsettings.json")));
                Assert.IsFalse(File.Exists(Path.Combine(snapshot.WorkspaceRootPath, "Senparc.Web", "obj", "project.assets.json")));
                Assert.IsFalse(Directory.Exists(Path.Combine(snapshot.WorkspaceRootPath, ".git")));
            }
            finally
            {
                XncfDevelopmentWorkspaceService.TryDeleteWorkspace(jobId);
                Directory.Delete(layout.Root, recursive: true);
            }
        }

        [TestMethod]
        public void ValidateWritableCodeFile_ShouldRejectBuildAndConfigurationFiles()
        {
            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateWritableCodeFile("Senparc.Xncf.Sample.csproj"));
            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateWritableCodeFile("appsettings.json"));
            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateWritableCodeFile("Directory.Build.props"));
            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateWritableCodeFile("Domain/Migrations/Sqlite/20270101000000_Manual.cs"));

            XncfWorkspaceFileService.ValidateWritableCodeFile(Path.Combine("Domain", "Sample.cs"));
            XncfWorkspaceFileService.ValidateWritableCodeFile(Path.Combine("Areas", "Admin", "Index.cshtml"));
        }

        [TestMethod]
        public void ValidateGeneratedMigrationFile_ShouldAllowOnlyProviderMigrationSources()
        {
            XncfWorkspaceFileService.ValidateGeneratedMigrationFile(
                "Domain/Migrations/Sqlite/20270101000000_AddRecord.cs");
            XncfWorkspaceFileService.ValidateGeneratedMigrationFile(
                "Domain/Migrations/SqlServer/ModuleSenparcEntities_SqlServerModelSnapshot.cs");

            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateGeneratedMigrationFile(
                    "Domain/Migrations/../../Senparc.Web/Program.cs"));
            Assert.ThrowsException<UnauthorizedAccessException>(() =>
                XncfWorkspaceFileService.ValidateGeneratedMigrationFile(
                    "Domain/Migrations/Unsupported/20270101000000_AddRecord.cs"));
        }

        [TestMethod]
        public async Task BuildModuleDiff_ShouldReturnBoundedFileHashesAndRelativePaths()
        {
            var layout = CreateLayout();
            var jobId = "diff-" + Guid.NewGuid().ToString("N");
            try
            {
                var snapshot = await XncfDevelopmentWorkspaceService.CreateSnapshotAsync(
                    layout.SolutionPath,
                    jobId);
                var changedPath = Path.Combine(
                    snapshot.WorkspaceRootPath,
                    layout.ModuleName,
                    "Domain",
                    "Sample.cs");
                File.WriteAllText(changedPath, "public class Sample { public int Version => 2; }");
                var addedPath = Path.Combine(
                    snapshot.WorkspaceRootPath,
                    layout.ModuleName,
                    "Domain",
                    "Added.cs");
                File.WriteAllText(addedPath, "public class Added { }");

                var diff = XncfDevelopmentWorkspaceService.BuildModuleDiff(
                    layout.SolutionPath,
                    snapshot.WorkspaceSolutionFilePath,
                    layout.ModuleName,
                    isNewModule: false);

                Assert.IsTrue(diff.ChangedFiles.Any(file =>
                    file.RelativePath == "Domain/Sample.cs"
                    && file.ChangeKind == SourceLoopChangeKind.Modified
                    && !string.IsNullOrWhiteSpace(file.OldSha256)
                    && !string.IsNullOrWhiteSpace(file.NewSha256)));
                Assert.IsTrue(diff.ChangedFiles.Any(file =>
                    file.RelativePath == "Domain/Added.cs"
                    && file.ChangeKind == SourceLoopChangeKind.Added));
                Assert.IsTrue(diff.ChangedFiles.All(file =>
                    !Path.IsPathRooted(file.RelativePath)
                    && !file.RelativePath.Contains("..", StringComparison.Ordinal)));
                Assert.IsTrue(diff.ChangedBytes > 0);
            }
            finally
            {
                XncfDevelopmentWorkspaceService.TryDeleteWorkspace(jobId);
                Directory.Delete(layout.Root, recursive: true);
            }
        }

        private static TestLayout CreateLayout()
        {
            const string moduleName = "Demo.Xncf.Sample";
            var root = Path.Combine(Path.GetTempPath(), "NcfXncfDevelopmentWorkspaceTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Directory.CreateDirectory(Path.Combine(root, ".git"));
            Directory.CreateDirectory(Path.Combine(root, "Senparc.Web", "obj"));
            Directory.CreateDirectory(Path.Combine(root, moduleName, "Domain"));
            var solution = Path.Combine(root, "Demo.sln");
            File.WriteAllText(solution,
                "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"Senparc.Web\", \"Senparc.Web\\Senparc.Web.csproj\", \"{00000000-0000-0000-0000-000000000001}\"\nEndProject\n" +
                "Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"Demo\", \"Demo.Xncf.Sample\\Demo.Xncf.Sample.csproj\", \"{00000000-0000-0000-0000-000000000002}\"\nEndProject\n");
            File.WriteAllText(Path.Combine(root, "Senparc.Web", "Senparc.Web.csproj"),
                "<Project><ItemGroup><ProjectReference Include=\"..\\Demo.Xncf.Sample\\Demo.Xncf.Sample.csproj\" /></ItemGroup></Project>");
            File.WriteAllText(Path.Combine(root, "Senparc.Web", "Program.cs"), "// host");
            File.WriteAllText(Path.Combine(root, "Senparc.Web", "appsettings.json"), "{ \"secret\": true }");
            File.WriteAllText(Path.Combine(root, "Senparc.Web", "obj", "project.assets.json"), "ignored");
            File.WriteAllText(Path.Combine(root, moduleName, moduleName + ".csproj"), "<Project />");
            File.WriteAllText(Path.Combine(root, moduleName, "Domain", "Sample.cs"), "public class Sample { }");
            return new TestLayout(root, solution, moduleName);
        }

        private sealed record TestLayout(string Root, string SolutionPath, string ModuleName);
    }
}

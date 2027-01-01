using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;

namespace Senparc.Xncf.XncfBuilder.Tests.Functions;

[TestClass]
public sealed class XncfDevelopmentWorkspaceGitServiceTests
{
    [TestMethod]
    public async Task InitializeAndCommit_ShouldVersionOnlyTheIsolatedModule()
    {
        var root = Path.Combine(Path.GetTempPath(), "XncfWorkspaceGitTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "Demo.csproj"), "<Project />");
            await XncfDevelopmentWorkspaceGitService.InitializeAsync(root, "xncfdev-test", CancellationToken.None);

            var initial = await XncfDevelopmentWorkspaceGitService.GetStatusAsync(root, CancellationToken.None);
            Assert.AreEqual("xncfdev-test", initial.Branch);
            Assert.IsFalse(initial.HasChanges);

            await File.WriteAllTextAsync(Path.Combine(root, "Demo.cs"), "public sealed class Demo { }");
            var changed = await XncfDevelopmentWorkspaceGitService.GetStatusAsync(root, CancellationToken.None);
            Assert.IsTrue(changed.HasChanges);
            StringAssert.Contains(changed.Changes, "Demo.cs");

            var commit = await XncfDevelopmentWorkspaceGitService.CommitAsync(
                root,
                "Add demo module code",
                CancellationToken.None);
            Assert.AreEqual("xncfdev-test", commit.Branch);
            Assert.AreEqual(40, commit.Commit.Length);

            var clean = await XncfDevelopmentWorkspaceGitService.GetStatusAsync(root, CancellationToken.None);
            Assert.IsFalse(clean.HasChanges);
            Assert.AreEqual(commit.Commit, clean.HeadCommit);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task Commit_ShouldRejectEmptyChangesAndInvalidMessages()
    {
        var root = Path.Combine(Path.GetTempPath(), "XncfWorkspaceGitTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "Demo.csproj"), "<Project />");
            await XncfDevelopmentWorkspaceGitService.InitializeAsync(root, "xncfdev-test", CancellationToken.None);

            await Assert.ThrowsExceptionAsync<InvalidOperationException>(() =>
                XncfDevelopmentWorkspaceGitService.CommitAsync(root, "No changes", CancellationToken.None));
            await Assert.ThrowsExceptionAsync<ArgumentException>(() =>
                XncfDevelopmentWorkspaceGitService.CommitAsync(root, new string('x', 201), CancellationToken.None));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

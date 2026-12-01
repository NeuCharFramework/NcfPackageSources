using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.XncfBuilder.Domain.Services.Development;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Tests.Functions;

[TestClass]
public class XncfGitWorktreeServiceTests
{
    [TestMethod]
    public async Task CreateAndRemoveAsync_UsesGeneratedBranchUnderConfiguredRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "NcfGitWorktreeTests", Guid.NewGuid().ToString("N"));
        var repository = Path.Combine(root, "repo");
        var worktrees = Path.Combine(root, "worktrees");
        Directory.CreateDirectory(repository);
        try
        {
            await GitAsync(repository, "init", "-q");
            await GitAsync(repository, "config", "user.email", "tests@example.test");
            await GitAsync(repository, "config", "user.name", "Source Loop Tests");
            File.WriteAllText(Path.Combine(repository, "README.md"), "source loop");
            await GitAsync(repository, "add", "README.md");
            await GitAsync(repository, "commit", "-qm", "initial");

            var changeSetId = Guid.NewGuid();
            var service = new XncfGitWorktreeService(worktrees);
            var descriptor = await service.CreateAsync(
                repository,
                "HEAD",
                changeSetId.ToString("D"));

            Assert.IsTrue(descriptor.BranchName.StartsWith("codex/source-loop-", StringComparison.Ordinal));
            Assert.IsTrue(File.Exists(Path.Combine(descriptor.WorktreePath, "README.md")));
            Assert.IsTrue(descriptor.WorktreePath.StartsWith(worktrees, StringComparison.Ordinal));

            await service.RemoveAsync(descriptor);
            Assert.IsFalse(Directory.Exists(descriptor.WorktreePath));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static async Task GitAsync(string workingDirectory, params string[] arguments)
    {
        var info = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }
        using var process = Process.Start(info)
            ?? throw new InvalidOperationException("Git was not available.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(await process.StandardError.ReadToEndAsync());
        }
    }
}

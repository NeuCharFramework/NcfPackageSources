/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: XncfGitWorktreeService.cs
    File description: Bounded Git worktree provider for Source Loop review

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Domain.Services.Development;

/// <summary>Describes one server-created isolated Git worktree.</summary>
public sealed record XncfGitWorktreeDescriptor(
    string RepositoryRoot,
    string WorktreePath,
    string BranchName,
    string BaseRevision,
    string ChangeSetId);

/// <summary>
/// Creates and removes bounded Git worktrees. It never merges, pushes, or modifies
/// the target branch; callers must keep publication behind ChangeSet approval.
/// </summary>
public sealed class XncfGitWorktreeService
{
    private readonly string _worktreeRoot;

    public XncfGitWorktreeService(string worktreeRoot)
    {
        if (string.IsNullOrWhiteSpace(worktreeRoot))
        {
            throw new ArgumentException("A worktree root is required.", nameof(worktreeRoot));
        }

        _worktreeRoot = Path.GetFullPath(worktreeRoot);
        Directory.CreateDirectory(_worktreeRoot);
    }

    /// <summary>
    /// Creates a server-generated branch and detached-safe worktree from a verified revision.
    /// </summary>
    public async Task<XncfGitWorktreeDescriptor> CreateAsync(
        string repositoryRoot,
        string baseRevision,
        string changeSetId,
        CancellationToken cancellationToken = default)
    {
        var repository = ValidateRepositoryRoot(repositoryRoot);
        var revision = Require(baseRevision, nameof(baseRevision));
        var changeSet = Require(changeSetId, nameof(changeSetId));
        if (!Guid.TryParse(changeSet, out var parsedChangeSet))
        {
            throw new ArgumentException("The ChangeSet id is invalid.", nameof(changeSetId));
        }

        await RunGitAsync(
            repository,
            ["rev-parse", "--verify", $"{revision}^{{commit}}"],
            cancellationToken).ConfigureAwait(false);

        var branchName = $"codex/source-loop-{parsedChangeSet:N}";
        var worktreePath = Path.Combine(_worktreeRoot, parsedChangeSet.ToString("N"));
        if (Directory.Exists(worktreePath))
        {
            throw new InvalidOperationException("The Source Loop worktree already exists.");
        }

        await RunGitAsync(
            repository,
            ["worktree", "add", "-b", branchName, worktreePath, revision],
            cancellationToken).ConfigureAwait(false);

        return new(repository, worktreePath, branchName, revision, parsedChangeSet.ToString("D"));
    }

    /// <summary>Removes only a worktree located under the configured worktree root.</summary>
    public async Task RemoveAsync(
        XncfGitWorktreeDescriptor descriptor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(descriptor);
        var repository = ValidateRepositoryRoot(descriptor.RepositoryRoot);
        var worktree = Path.GetFullPath(descriptor.WorktreePath);
        if (!IsWithin(_worktreeRoot, worktree))
        {
            throw new InvalidOperationException("The worktree path is outside the configured root.");
        }

        await RunGitAsync(
            repository,
            ["worktree", "remove", "--force", worktree],
            cancellationToken).ConfigureAwait(false);
    }

    private string ValidateRepositoryRoot(string repositoryRoot)
    {
        var root = Path.GetFullPath(Require(repositoryRoot, nameof(repositoryRoot)));
        if (!Directory.Exists(root)
            || string.Equals(Path.GetFileName(root), ".git", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The Git repository root is invalid.");
        }
        if (IsWithin(_worktreeRoot, root))
        {
            throw new InvalidOperationException("The repository cannot be inside the worktree root.");
        }
        return root;
    }

    private static async Task<string> RunGitAsync(
        string workingDirectory,
        string[] arguments,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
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
            ?? throw new InvalidOperationException("Git could not be started.");
        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        var error = await process.StandardError.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Git operation failed: {error.Trim()}");
        }
        return output.Trim();
    }

    private static bool IsWithin(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative == "."
            || (!relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                && !Path.IsPathRooted(relative));
    }

    private static string Require(string value, string name) =>
        string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A value is required.", name)
            : value.Trim();
}

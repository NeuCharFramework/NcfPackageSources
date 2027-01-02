/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: XncfDevelopmentWorkspaceGitService.cs
    File description: Senparc.Xncf.XncfBuilder.Domain.Services.Development related implementation

    Created by: Senparc - 20270101

    Modified by: Senparc - 20270102
    Change description: v1.0.4-preview.5 Align the module-reported version with the package version.

----------------------------------------------------------------*/

using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.XncfBuilder.Domain.Services.Development;

public sealed record XncfDevelopmentGitStatus(
    string Branch,
    string HeadCommit,
    bool HasChanges,
    string Changes);

public sealed record XncfDevelopmentGitCommit(
    string Commit,
    string Branch,
    string Message);

internal static class XncfDevelopmentWorkspaceGitService
{
    private static readonly string HooksPath = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";

    public static async Task InitializeAsync(
        string moduleDirectory,
        string branchName,
        CancellationToken cancellationToken)
    {
        var root = ValidateModuleDirectory(moduleDirectory);
        var gitDirectory = Path.Combine(root, ".git");
        if (Directory.Exists(gitDirectory) || File.Exists(gitDirectory))
        {
            throw new InvalidOperationException("隔离 XNCF 模块已包含 Git 元数据，拒绝复用不受信任的仓库。");
        }

        await RunGitAsync(root, ["-c", $"core.hooksPath={HooksPath}", "init", "--initial-branch", branchName], cancellationToken)
            .ConfigureAwait(false);
        await RunGitAsync(root, ["config", "--local", "user.name", "XNCF Workspace"], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(root, ["config", "--local", "user.email", "xncf-workspace@localhost"], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(root, ["config", "--local", "commit.gpgsign", "false"], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(root, ["config", "--local", "core.hooksPath", HooksPath], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(root, ["add", "--all", "--", "."], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(
                root,
                ["-c", $"core.hooksPath={HooksPath}", "commit", "--allow-empty", "--no-gpg-sign", "-m", "Initial isolated XNCF module snapshot"],
                cancellationToken)
            .ConfigureAwait(false);
    }

    public static async Task<XncfDevelopmentGitStatus> GetStatusAsync(
        string moduleDirectory,
        CancellationToken cancellationToken)
    {
        var root = ValidateRepository(moduleDirectory);
        var branch = await RunGitAsync(root, ["branch", "--show-current"], cancellationToken).ConfigureAwait(false);
        var commit = await RunGitAsync(root, ["rev-parse", "--verify", "HEAD"], cancellationToken).ConfigureAwait(false);
        var changes = await RunGitAsync(root, ["status", "--short", "--untracked-files=all"], cancellationToken)
            .ConfigureAwait(false);
        return new(branch, commit, !string.IsNullOrWhiteSpace(changes), changes);
    }

    public static async Task<XncfDevelopmentGitCommit> CommitAsync(
        string moduleDirectory,
        string message,
        CancellationToken cancellationToken)
    {
        var root = ValidateRepository(moduleDirectory);
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 200)
        {
            throw new ArgumentException("Git 提交说明必须为 1 到 200 个字符。", nameof(message));
        }

        var changes = await RunGitAsync(root, ["status", "--short", "--untracked-files=all"], cancellationToken)
            .ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(changes))
        {
            throw new InvalidOperationException("隔离 XNCF 模块没有待提交的 Git 更改。");
        }

        await RunGitAsync(root, ["add", "--all", "--", "."], cancellationToken).ConfigureAwait(false);
        await RunGitAsync(
                root,
                ["-c", $"core.hooksPath={HooksPath}", "commit", "--no-gpg-sign", "-m", message.Trim()],
                cancellationToken)
            .ConfigureAwait(false);
        var status = await GetStatusAsync(root, cancellationToken).ConfigureAwait(false);
        return new(status.HeadCommit, status.Branch, message.Trim());
    }

    private static string ValidateModuleDirectory(string moduleDirectory)
    {
        var root = Path.GetFullPath(moduleDirectory ?? throw new ArgumentNullException(nameof(moduleDirectory)));
        if (!Directory.Exists(root) || File.Exists(Path.Combine(root, ".git")))
        {
            throw new DirectoryNotFoundException("隔离 XNCF 模块目录不存在或 Git 元数据不受支持。");
        }
        return root;
    }

    private static string ValidateRepository(string moduleDirectory)
    {
        var root = ValidateModuleDirectory(moduleDirectory);
        if (!Directory.Exists(Path.Combine(root, ".git")))
        {
            throw new InvalidOperationException("隔离 XNCF 模块 Git 仓库尚未初始化。");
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
        startInfo.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        startInfo.Environment["GIT_CONFIG_GLOBAL"] = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        startInfo.Environment["GIT_TERMINAL_PROMPT"] = "0";
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("无法启动 Git；请在服务器安装 Git 并配置 PATH。");
        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        var output = await outputTask.ConfigureAwait(false);
        var error = await errorTask.ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"隔离 XNCF Git 操作失败：{error.Trim()}");
        }
        return output.Trim();
    }
}

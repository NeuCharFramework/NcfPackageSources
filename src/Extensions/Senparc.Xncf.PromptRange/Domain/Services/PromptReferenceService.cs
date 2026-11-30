/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: PromptReferenceService.cs
    File description: Related implementation.

    Created by: Senparc - 20261104

    Modified by: Senparc - 20261105
    Change description: v0.20.14 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.20.16 Localized PromptRange administration and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.17.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Repository;
using Senparc.Xncf.PromptRange.Abstractions.References;
using Senparc.Xncf.PromptRange.Abstractions.Skills;
using Senparc.Xncf.PromptRange.Domain.Models.DatabaseModel;
using Senparc.Xncf.PromptRange.Models.DatabaseModel.Dto;

namespace Senparc.Xncf.PromptRange.Domain.Services;

public sealed class PromptReferenceService : IPromptReferenceService
{
    private readonly IRepositoryBase<PromptItem> _repository;
    private readonly PromptResultService _results;

    /// <summary>
    /// Initializes prompt reference validation and scoring services.
    /// </summary>
    /// <param name="repository">Prompt-item repository.</param>
    /// <param name="results">Prompt-result scoring service.</param>
    public PromptReferenceService(IRepositoryBase<PromptItem> repository, PromptResultService results)
    {
        _repository = repository;
        _results = results;
    }

    /// <summary>
    /// Loads a prompt item restricted to PromptRange prompt-kind ranges.
    /// </summary>
    /// <param name="id">The prompt item identifier.</param>
    /// <returns>The referenced prompt item.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when the prompt is unavailable.</exception>
    private async Task<PromptItem> GetAsync(int id)
    {
        var db = _repository.BaseDB.BaseDataContext;
        return await (from item in db.Set<PromptItem>()
                      join range in db.Set<Models.DatabaseModel.PromptRange>() on item.RangeId equals range.Id
                      where item.Id == id && range.Kind == SkillKind.Prompt
                      select item).SingleOrDefaultAsync()
            ?? throw new NcfExceptionBase("The referenced PromptCode is not available.");
    }

    /// <summary>
    /// Projects a prompt item into its reference score contract.
    /// </summary>
    /// <param name="item">The prompt item.</param>
    /// <returns>The reference information.</returns>
    private static PromptReferenceInfo Info(PromptItem item) => new(
        item.Id, item.FullVersion, item.RobotScore ?? -1, item.HumanScore ?? -1,
        item.FinalScore ?? item.EvalAvgScore, HasBenchmark(item));

    /// <summary>
    /// Determines whether expected-result JSON contains at least one benchmark value.
    /// </summary>
    /// <param name="item">The prompt item.</param>
    /// <returns><see langword="true"/> when a usable benchmark exists.</returns>
    private static bool HasBenchmark(PromptItem item)
    {
        if (string.IsNullOrWhiteSpace(item.ExpectedResultsJson)) return false;
        try
        {
            return JsonConvert.DeserializeObject<List<string>>(item.ExpectedResultsJson)?
                .Any(value => !string.IsNullOrWhiteSpace(value)) == true;
        }
        catch (JsonException)
        {
            Senparc.CO2NET.Trace.SenparcTrace.SendCustomLog("PromptRange benchmark",
                $"PromptItem {item.Id} has invalid benchmark JSON; AI scoring is unavailable.");
            return false;
        }
    }

    /// <summary>
    /// Applies a reference score and marks score properties modified for persistence.
    /// </summary>
    /// <param name="context">The EF Core context.</param>
    /// <param name="item">The prompt item.</param>
    /// <param name="score">The validated score.</param>
    /// <param name="robot">Whether the score is a robot score.</param>
    internal static void ApplyScore(DbContext context, PromptItem item, decimal score, bool robot)
    {
        item.SetReferenceScore(score, robot);
        // Repeating a cached value must still win over an intervening save from another request.
        var entry = context.Entry(item);
        entry.Property(value => value.FinalScore).IsModified = true;
        entry.Property(robot ? nameof(PromptItem.RobotScore) : nameof(PromptItem.HumanScore)).IsModified = true;
    }

    /// <summary>
    /// Validates reference ranges and verifies that referenced PromptCode content has not changed.
    /// </summary>
    /// <param name="content">The source content containing references.</param>
    /// <param name="references">The reference ranges and PromptCode versions.</param>
    /// <exception cref="NcfExceptionBase">Thrown when a reference is invalid or its content no longer matches.</exception>
    public async Task ValidateAsync(string content, IReadOnlyList<PromptReference> references)
    {
        PromptReference.ValidateRanges(content, references);
        if (references == null) return;
        foreach (var reference in references)
        {
            var item = await GetAsync(reference.PromptItemId);
            if (item.FullVersion != reference.PromptCode ||
                !string.Equals(content.Substring(reference.Start, reference.Length), item.Content, StringComparison.Ordinal))
                throw new NcfExceptionBase("Referenced prompt content has changed. Remove the reference or insert the prompt again.");
        }
    }

    /// <summary>
    /// Returns scoring metadata for one referenced PromptCode.
    /// </summary>
    /// <param name="promptItemId">The prompt-item identifier.</param>
    /// <returns>Reference identity, scores, and benchmark availability.</returns>
    public async Task<PromptReferenceInfo> GetInfoAsync(int promptItemId) => Info(await GetAsync(promptItemId));

    /// <summary>
    /// Applies and persists a human/reference score while preserving concurrent score updates.
    /// </summary>
    /// <param name="promptItemId">The prompt-item identifier.</param>
    /// <param name="score">The score to store.</param>
    /// <returns>The refreshed reference scoring metadata.</returns>
    public async Task<PromptReferenceInfo> ScoreAsync(int promptItemId, decimal score)
    {
        var item = await GetAsync(promptItemId);
        ApplyScore(_repository.BaseDB.BaseDataContext, item, score, false);
        await _repository.BaseDB.BaseDataContext.SaveChangesAsync();
        await _repository.BaseDB.BaseDataContext.Entry(item).ReloadAsync();
        return Info(item);
    }

    /// <summary>
    /// Evaluates and persists an AI score against a PromptCode benchmark.
    /// </summary>
    /// <param name="promptItemId">The prompt-item identifier.</param>
    /// <param name="context">Optional scoring context, limited to 64,000 characters.</param>
    /// <param name="result">The generated result, limited to 64,000 characters.</param>
    /// <returns>The refreshed reference scoring metadata.</returns>
    /// <exception cref="NcfExceptionBase">Thrown when input limits fail or no benchmark exists.</exception>
    public async Task<PromptReferenceInfo> ScoreWithAIAsync(int promptItemId, string context, string result)
    {
        if (string.IsNullOrWhiteSpace(result) || result.Length > 64000 || (context?.Length ?? 0) > 64000)
            throw new NcfExceptionBase("A non-empty result and context of at most 64000 characters each are required.");
        var item = await GetAsync(promptItemId);
        if (!Info(item).HasBenchmark) throw new NcfExceptionBase("This PromptCode has no benchmark.");
        var score = await _results.EvaluateReferenceAsync(promptItemId, context, result);
        // Reload after the AI call so a concurrent manual score is retained as a source.
        await _repository.BaseDB.BaseDataContext.Entry(item).ReloadAsync();
        item = await GetAsync(promptItemId);
        ApplyScore(_repository.BaseDB.BaseDataContext, item, score, true);
        await _repository.BaseDB.BaseDataContext.SaveChangesAsync();
        await _repository.BaseDB.BaseDataContext.Entry(item).ReloadAsync();
        return Info(item);
    }
}

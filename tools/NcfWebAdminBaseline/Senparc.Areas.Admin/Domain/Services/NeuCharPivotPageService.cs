/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharPivotPageService.cs
    File description: Tenant and owner scoped Pivot page revision service

    Created by: Senparc - 20261201

----------------------------------------------------------------*/

using Senparc.Areas.Admin.ACL;
using Senparc.Areas.Admin.Domain.Models.DatabaseModel;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Shared.Abstractions.Looping;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Areas.Admin.Domain.Services;

/// <summary>
/// Provides owner-scoped persistence operations for safe Pivot pages.
/// Every query includes the current administrator owner predicate in addition
/// to the tenant-aware repository filter inherited from NCF.
/// </summary>
public sealed class NeuCharPivotPageService : BaseClientService<NeuCharPivotPage>
{
    private readonly INeuCharPivotPageRepository _pageRepository;
    private readonly NeuCharPivotPageRevisionService _revisionService;

    public NeuCharPivotPageService(
        INeuCharPivotPageRepository pageRepository,
        NeuCharPivotPageRevisionService revisionService,
        IServiceProvider serviceProvider)
        : base(pageRepository, serviceProvider)
    {
        _pageRepository = pageRepository;
        _revisionService = revisionService;
    }

    /// <summary>Loads a page only when it belongs to the current administrator.</summary>
    public Task<NeuCharPivotPage> GetOwnedAsync(int pageId, int adminUserId) =>
        GetObjectAsync(page => page.Id == pageId && page.AdminUserId == adminUserId);

    /// <summary>Loads a page by its normalized key only for the current administrator.</summary>
    public Task<NeuCharPivotPage> GetOwnedByPageKeyAsync(string pageKey, int adminUserId) =>
        GetObjectAsync(page =>
            page.PageKey == NeuCharPivotPage.NormalizePageKey(pageKey) &&
            page.AdminUserId == adminUserId);

    /// <summary>Persists an owner-checked page after a state transition.</summary>
    public Task SavePageAsync(NeuCharPivotPage page) => SaveObjectAsync(page);

    /// <summary>Creates a tenant-bound page identity from server-provided owner data.</summary>
    public async Task<NeuCharPivotPage> CreateAsync(
        string pageKey,
        string name,
        int adminUserId)
    {
        var page = new NeuCharPivotPage(pageKey, name, adminUserId);
        await SaveObjectAsync(page).ConfigureAwait(false);
        return page;
    }

    /// <summary>
    /// Creates an immutable draft revision after the caller has validated the DSL.
    /// The page and revision are both checked against the current administrator.
    /// </summary>
    public async Task<NeuCharPivotPageRevision> CreateDraftRevisionAsync(
        int pageId,
        string definitionJson,
        int schemaVersion,
        int adminUserId,
        Guid? changeSetId = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = await GetOwnedAsync(pageId, adminUserId).ConfigureAwait(false)
            ?? throw new KeyNotFoundException("The Pivot page does not exist.");
        page.AdvanceRevision();
        await SaveObjectAsync(page).ConfigureAwait(false);

        var revision = new NeuCharPivotPageRevision(
            page.Id,
            page.CurrentRevision,
            schemaVersion,
            definitionJson,
            adminUserId,
            changeSetId);
        await _revisionService.SaveAsync(revision).ConfigureAwait(false);
        return revision;
    }

    /// <summary>Loads an owned revision through both page and owner boundaries.</summary>
    public async Task<NeuCharPivotPageRevision> GetOwnedRevisionAsync(
        int pageId,
        int revision,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = await GetOwnedAsync(pageId, adminUserId).ConfigureAwait(false);
        if (page == null)
        {
            return null;
        }

        return await _revisionService.GetObjectAsync(
            item => item.PageId == page.Id &&
                    item.Revision == revision &&
                    item.AdminUserId == adminUserId).ConfigureAwait(false);
    }

    /// <summary>Loads one revision by id through its owner page boundary.</summary>
    public async Task<NeuCharPivotPageRevision> GetOwnedRevisionByIdAsync(
        int pageId,
        int revisionId,
        int adminUserId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var page = await GetOwnedAsync(pageId, adminUserId).ConfigureAwait(false);
        if (page == null)
        {
            return null;
        }

        return await _revisionService.GetObjectAsync(
            item => item.Id == revisionId &&
                    item.PageId == page.Id &&
                    item.AdminUserId == adminUserId).ConfigureAwait(false);
    }

    /// <summary>Persists a revision after a publish or rollback state transition.</summary>
    public Task SaveRevisionAsync(NeuCharPivotPageRevision revision) =>
        _revisionService.SaveAsync(revision);
}

/// <summary>Persists page revisions while retaining the repository tenant filter.</summary>
public sealed class NeuCharPivotPageRevisionService : BaseClientService<NeuCharPivotPageRevision>
{
    public NeuCharPivotPageRevisionService(
        INeuCharPivotPageRevisionRepository repository,
        IServiceProvider serviceProvider)
        : base(repository, serviceProvider)
    {
    }

    /// <summary>Saves a revision created by the page service.</summary>
    public Task SaveAsync(NeuCharPivotPageRevision revision) =>
        SaveObjectAsync(revision);
}

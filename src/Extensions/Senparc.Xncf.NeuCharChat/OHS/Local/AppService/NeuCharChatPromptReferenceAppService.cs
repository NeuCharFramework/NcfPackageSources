/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: NeuCharChatPromptReferenceAppService.cs
    File description: Related implementation.

    Created by: Senparc - 20261104

    Modified by: Senparc - 20261105
    Change description: v0.12.26 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261127
    Change description: v0.12.30 Added StartChatToolTask for admin-driven chat-tool runs with async task monitoring

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 enhance workspace runtime capabilities in NeuCharChat

    Modified by: Senparc - 20261203
    Change description: v1.0.1-preview.3 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261204
    Change description: v1.0.2-preview.4 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/
using System;
using System.Threading.Tasks;
using Senparc.Xncf.NeuCharChat.Domain.Services;
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Xncf.AreaBase.Admin.Filters;
using Senparc.Xncf.PromptRange.Abstractions.References;

namespace Senparc.Xncf.NeuCharChat.OHS.Local.AppService;

[NeuCharChatOrJwtAuthorize(NcfAuthorizationPolicyNames.AdminOnly)]
public sealed class NeuCharChatPromptReferenceAppService : NeuCharChatAppServiceBase
{
    /// <summary>
    /// Initializes the PromptRange reference application service.
    /// </summary>
    /// <param name="serviceProvider">The request service provider used by the base service.</param>
    public NeuCharChatPromptReferenceAppService(IServiceProvider serviceProvider) : base(serviceProvider) { }

    /// <summary>
    /// Scores a persisted NeuCharChat message against a PromptRange item using AI.
    /// </summary>
    /// <param name="request">The message and PromptRange item identifiers.</param>
    /// <returns>The scored prompt-reference response wrapped in an application response.</returns>
    [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
    public Task<AppResponseBase<PromptReferenceInfo>> ScoreWithAIAsync(NeuCharChatPromptScoreRequest request)
    {
        return this.GetResponseAsync<PromptReferenceInfo>(async (response, logger) =>
        {
            return await GetService<NeuCharChatMessageService>().ScorePromptReferenceWithAIAsync(
                GetCurrentAdminUserInfoId(), request.MessageId, request.PromptItemId);
        });
    }
}

public sealed class NeuCharChatPromptScoreRequest
{
    public int MessageId { get; set; }
    public int PromptItemId { get; set; }
}

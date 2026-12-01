/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ChatGroupMemberService.cs
    File description: ChatGroupMemberService related implementation

    Created by: Senparc - 20241017

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.19.4 Localized agent management and task surfaces

    Modified by: Senparc - 20261127
    Change description: v0.20.0.0 Add admin chat-tool task orchestration and MCP-aware chat improvements.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Add admin chat-tool task orchestration and MCP-aware chat improvements.

----------------------------------------------------------------*/

using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel;
using Senparc.Xncf.AgentsManager.Models.DatabaseModel.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.AgentsManager.Domain.Services
{
    public class ChatGroupMemberService : ServiceBase<ChatGroupMember>
    {
        /// <summary>
        /// Initializes the local ChatGroup member persistence service.
        /// </summary>
        /// <param name="repo">The repository for member entities.</param>
        /// <param name="serviceProvider">The dependency provider used by the base service.</param>
        public ChatGroupMemberService(IRepositoryBase<ChatGroupMember> repo, IServiceProvider serviceProvider) : base(repo, serviceProvider)
        {
        }
    }
}

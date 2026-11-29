/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: KnowledgeBasesDetailRequest.cs
    File description: KnowledgeBasesDetailRequest related implementation

    Created by: Senparc - 20250717

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.8.4 Localized knowledge base management and runtime surfaces

    Modified by: Senparc - 20261127
    Change description: v0.8.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Senparc.Xncf.KnowledgeBase.OHS.Local.PL.Request
{
    public class KnowledgeBasesDetailRequest
    {
        /// <summary>
        /// Gets or sets the knowledge-base identifier represented as request text.
        /// </summary>
        public string KnowledgeBasesId { get; set; }
        /// <summary>
        /// Gets or sets the content-type discriminator.
        /// </summary>
        public int ContentType { get; set; }
        /// <summary>
        /// Gets or sets the content or chunk text.
        /// </summary>
        public string Content { get; set; }
    }
}

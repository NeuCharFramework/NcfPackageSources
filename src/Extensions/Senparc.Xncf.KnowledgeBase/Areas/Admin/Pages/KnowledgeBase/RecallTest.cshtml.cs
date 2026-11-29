/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: RecallTest.cshtml.cs
    File description: RecallTest.cshtml related implementation

    Created by: Senparc - 20260215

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
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Senparc.Ncf.Service;

namespace Senparc.Xncf.KnowledgeBase.Areas.Admin.Pages.KnowledgeBase
{
    public class RecallTestModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        /// <summary>
        /// Initializes the KnowledgeBase recall-test page model.
        /// </summary>
        /// <param name="xncfModuleService">The lazy module service required by the base page.</param>
        public RecallTestModel(Lazy<XncfModuleService> xncfModuleService) : base(xncfModuleService)
        {
            CurrentMenu = "RecallTest";
        }

        /// <summary>
        /// Handles the initial recall-test page request; test data is loaded by
        /// client-side calls after the page has rendered.
        /// </summary>
        public Task OnGetAsync()
        {
            return Task.CompletedTask;
        }
    }
}

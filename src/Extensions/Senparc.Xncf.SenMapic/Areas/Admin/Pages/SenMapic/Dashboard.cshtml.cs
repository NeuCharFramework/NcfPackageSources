/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Dashboard.cshtml.cs
    File description: SenMapic module dashboard page model

    Created by: Senparc - 20270102

    Modified by: Senparc - 20270102
    Change description: v1.0.2-preview.7 Add a module dashboard and make saved crawl-task management and details usable.

----------------------------------------------------------------*/

using Senparc.Ncf.Service;
using System;

namespace Senparc.Xncf.SenMapic.Areas.Admin.Pages.SenMapic
{
    public class DashboardModel : Senparc.Ncf.AreaBase.Admin.AdminXncfModulePageModelBase
    {
        public DashboardModel(Lazy<XncfModuleService> xncfModuleService) : base(xncfModuleService)
        {
        }
    }
}

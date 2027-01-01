/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: Dashboard.cshtml.cs
    File description: SenMapic module dashboard page model

    Created by: Senparc - 20270102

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

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Index.cshtml.cs
    File description: Index.cshtml related implementation

    Created by: Senparc - 20260704

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.0.19 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.0.20 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Ncf.XncfBase.Functions;

namespace Senparc.IntegrationSample.Pages
{
    public class XncfRegisterItem
    {
        public IXncfRegister XncfRegister { get; set; }
        public List<RegisterFunctionInfo> RegisterFunctionInfoList { get; set; }


        public class RegisterFunctionInfo
        {
            public string Key { get; set; }
            public string Name { get; set; }
            public string Description { get; set; }
            public FunctionRenderBag FunctionRenderBag { get; set; }
            public List<FunctionParameterInfo> FunctionParameterInfoList { get; set; }
        }
    }

    public class IndexModel : PageModel
    {
        private readonly ILogger<IndexModel> _logger;
        private readonly IServiceProvider _serviceProvider;

        public IList<XncfRegisterItem> XncfRegisterList { get; set; }


        public IndexModel(ILogger<IndexModel> logger, IServiceProvider serviceProvider)
        {
            _logger = logger;
            this._serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Loads the registered XNCF modules and their function-render metadata
        /// for the integration sample page.
        /// </summary>
        public async Task OnGetAsync()
        {
            XncfRegisterList = new List<XncfRegisterItem>();

            //allRegister
            var xncfRegisterList = Senparc.Ncf.XncfBase.XncfRegisterManager.RegisterList
                                     .OrderByDescending(z => (z.GetType().GetCustomAttributes(typeof(XncfOrderAttribute), true).FirstOrDefault() as XncfOrderAttribute)?.Order)
                                     .ToList();

            foreach (var register in xncfRegisterList)
            {
                XncfRegisterItem registerItem = new();
                registerItem.XncfRegister = register;
                registerItem.RegisterFunctionInfoList = new List<XncfRegisterItem.RegisterFunctionInfo>();

                XncfRegisterList.Add(registerItem);

                if (Senparc.Ncf.XncfBase.Register.FunctionRenderCollection.TryGetValue(register.GetType(), out var functionGroup))
                {
                    if (functionGroup == null)
                    {
                        continue;
                    }
                    //var funClass = _serviceProvider.GetService(funtionBag.MethodInfo.DeclaringType) as IAppService;
                    //var funMethod = funClass.GetType().GetMethod()

                    //Legacy comment translated to English.
                    foreach (var funtionBag in functionGroup.Values)
                    {
                        try
                        {
                            var functionParameterInfos = await FunctionHelper.GetFunctionParameterInfoAsync(this._serviceProvider, funtionBag, true);

                            registerItem.RegisterFunctionInfoList.Add(new()
                            {
                                Key = funtionBag.Key,
                                Name = funtionBag.FunctionRenderAttribute.Name,
                                Description = funtionBag.FunctionRenderAttribute.Description,
                                FunctionRenderBag = funtionBag,
                                FunctionParameterInfoList = functionParameterInfos
                            });
                        }
                        catch (Exception ex)
                        {
                            await Console.Out.WriteLineAsync($"funtionBag 获取出错，可能模块未安装，模块：{register.Name}");
                        }
                        
                    }
                }
            }
        }

    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: AIModelStudioRequest.cs
    File description: AIModelStudioRequest related implementation

    Created by: Senparc - 20240131

    Modified by: Senparc - 20260702
    Change description: v0.11.0-preview2 synchronize changes within the master/main baseline and complete recursive dependency version handling

    Modified by: Senparc - 20260717
    Change description: v0.14.0-preview5 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v0.17.4 Localized AI fine-tuning and monitoring surfaces

    Modified by: Senparc - 20261127
    Change description: v0.17.4.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 fix: revert Senparc.AI version to 0.27.4 and enhance JSON action extraction

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Senparc.AI.Interfaces;
using Senparc.AI.AgentKernel;
using Senparc.CO2NET.Trace;
using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.FunctionRenders;
using Senparc.Ncf.XncfBase.Functions;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using System.Text.Json.Serialization;

namespace Senparc.Xncf.AIKernel.OHS.Local.PL
{
    public class AIModelStudioRequest_RunModelAsync : FunctionAppRequestBase
    {
        [Required]
        [LocalizedDescription(typeof(AIKernelResource), "Parameter.AI.Model")]//Legacy comment translated to English.
        [FunctionParameterUi(ParameterType.CheckBoxList, nameof(ModelOptions))]
        public string[] Model { get; set; }

        [JsonIgnore]
        public SelectionList ModelOptions { get; set; } = new SelectionList(SelectionType.CheckBoxList, new List<SelectionItem>());

        //Legacy comment translated to English.

        [Required]
        [MaxLength(1000)]
        [LocalizedDescription(typeof(AIKernelResource), "Parameter.AI.Prompt")]
        public string Prompt { get; set; }

    /// <inheritdoc />
    /// <remarks>
    /// Loads the model choices needed by the AI model studio request editor.
    /// </remarks>
    public override async Task LoadData(IServiceProvider serviceProvider)
        {
            try
            {

            List<ModelItem> settings =
            [
                //from appsettings.json read
                new("Default", Senparc.AI.Config.SenparcAiSetting, "appsettings.json"),
            ];

            if (Senparc.AI.Config.SenparcAiSetting is SenparcAiSetting aiSetting)
            {
                foreach (var item in aiSetting.Items ?? new System.Collections.Concurrent.ConcurrentDictionary<string, SenparcAiSetting>())
                {
                    settings.Add(new(item.Key, item.Value, "appsettings.json"));
                }
            }

            //Legacy comment translated to English.
            var aiModelService = serviceProvider.GetService<AIModelService>();
            var aiModels = await aiModelService.GetFullListAsync(z => z.Show, z => z.Alias, Ncf.Core.Enums.OrderingType.Ascending);
            foreach (var aiModel in aiModels)
            {
                var setting = aiModelService.BuildSenparcAiSetting(aiModelService.Mapper.Map<AIModelDto>(aiModel));
                settings.Add(new(aiModel.Alias, setting, AIKernelResource.Get("Parameter.AI.Source.Database")));
            }

            //Legacy comment translated to English.
            settings.ForEach(z =>
            {
                var value = z.ModelAlias;
                var text = z.DisplayText;
                ModelOptions.Items.Add(new SelectionItem(
                    value,
                    text,
                    AIKernelResource.Format("Parameter.AI.Source", "来源：{0}", z.From),
                    false)
                { BindData = z.SenparcAiSetting });
            });

            await base.LoadData(serviceProvider);

            }
            catch (Exception ex)
            {
                SenparcTrace.BaseExceptionLog(ex);
            }
        }

        class ModelItem
        {

            public string ModelAlias { get; set; }
            public string From { get; set; }
            public string DisplayText => $"{ModelAlias} - {SenparcAiSetting.AiPlatform} ({SenparcAiSetting.Endpoint})";
            public ISenparcAiSetting SenparcAiSetting { get; set; }

            /// <summary>
            /// Initializes one model selection item with its source metadata.
            /// </summary>
            /// <param name="modelAlias">The selectable model alias.</param>
            /// <param name="senparcAiSetting">The model settings bound to the selection.</param>
            /// <param name="from">The source display label.</param>
            public ModelItem(string modelAlias, ISenparcAiSetting senparcAiSetting, string from)
            {
                ModelAlias = modelAlias;
                SenparcAiSetting = senparcAiSetting;
                From = from;
            }


        }
    }
}

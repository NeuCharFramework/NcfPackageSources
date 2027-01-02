/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicTaskDto.cs
    File description: SenMapicTaskDto related implementation

    Created by: Senparc - 20250114

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;

namespace Senparc.Xncf.SenMapic.Models.DatabaseModel.Dto
{
    public class SenMapicTaskDto : DtoBase
    {
        public string Name { get; set; }
        public string StartUrl { get; set; }
        public int MaxThread { get; set; }
        public int MaxBuildMinutes { get; set; }
        public int MaxDeep { get; set; }
        public int MaxPageCount { get; set; }
    }

    public class SenMapicTask_CreateUpdateDto
    {
        public string Name { get; set; }
        public string StartUrl { get; set; }
        public int MaxThread { get; set; }
        public int MaxBuildMinutes { get; set; }
        public int MaxDeep { get; set; }
        public int MaxPageCount { get; set; }
        public bool StartImmediately { get; set; }
        public bool SaveHtmlToAppData { get; set; }

    }
} 
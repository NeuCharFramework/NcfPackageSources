/*----------------------------------------------------------------
    Copyright (C) 2026 Senparc

    File name: NeuCharSessionModule.cs
    File description: NeuCharSessionModule related implementation

    Created by: Senparc - 20260325

    Modified by: Senparc - 20261119
    Change description: v0.12.29 Localized administration, chat, and workflow surfaces

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 enhance workspace runtime capabilities in NeuChar

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Models;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Senparc.Xncf.NeuChar.Domain.Models.DatabaseModel
{
    /// <summary>
    ///Legacy comment translated to English.
    /// </summary>
    [Table(Register.DATABASE_PREFIX + nameof(NeuCharSessionModule))]
    [Serializable]
    public class NeuCharSessionModule : EntityBase<int>
    {
        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [Required]
        public int SessionId { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [Required, MaxLength(200)]
        public string XncfModuleUid { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [Required, MaxLength(200)]
        public string ModuleName { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [MaxLength(50)]
        public string ModuleVersion { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [Required]
        public DateTime AddedTime { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        [ForeignKey(nameof(SessionId))]
        public virtual NeuCharSession Session { get; private set; }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        private NeuCharSessionModule() { }

        /// <summary>
        ///Legacy comment translated to English.
        /// </summary>
        ///Legacy comment translated to English.
        ///Legacy comment translated to English.
        ///Legacy comment translated to English.
        ///Legacy comment translated to English.
        public NeuCharSessionModule(int sessionId, string xncfModuleUid, string moduleName, string moduleVersion)
        {
            SessionId = sessionId;
            XncfModuleUid = xncfModuleUid ?? throw new ArgumentNullException(nameof(xncfModuleUid));
            ModuleName = moduleName ?? "未知模块";
            ModuleVersion = moduleVersion;
            AddedTime = DateTime.Now;
        }
    }
}

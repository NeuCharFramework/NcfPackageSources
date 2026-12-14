/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: InstallerModuleRequirements.cs
    File description: Required module validation for host installation.

    Created by: Copilot - 20261214

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Exceptions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Senparc.Xncf.Installer.Domain.Services
{
    public class InstallerModuleUnavailableException : NcfExceptionBase
    {
        public InstallerModuleUnavailableException(string uid)
            : base($"Installation module is unavailable: {uid ?? "(null)"}")
        {
        }
    }

    public class InstallerModuleRequirements
    {
        public List<string> RequiredModuleUids { get; set; } = new();

        public List<string> ResolveSelections(IEnumerable<string> availableUids, IEnumerable<string> selectedUids)
        {
            var available = (availableUids ?? throw new ArgumentNullException(nameof(availableUids)))
                .ToDictionary(uid => uid, StringComparer.OrdinalIgnoreCase);
            var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new List<string>();
            foreach (var uid in RequiredModuleUids.Concat(selectedUids ?? Enumerable.Empty<string>()))
            {
                if (string.IsNullOrWhiteSpace(uid) || !available.TryGetValue(uid, out var canonicalUid))
                {
                    throw new InstallerModuleUnavailableException(uid);
                }

                if (selected.Add(canonicalUid))
                {
                    result.Add(canonicalUid);
                }
            }

            return result;
        }
    }
}

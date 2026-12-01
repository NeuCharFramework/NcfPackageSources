/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: Register.Thread.cs
    File description: Register.Thread related implementation

    Created by: Senparc - 20211124

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.12.16 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.12.16.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using Senparc.Ncf.XncfBase;
using Senparc.Ncf.XncfBase.Threads;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Senparc.Xncf.EmailExtension
{
    public partial class Register : IXncfThread
    {
        private static AutoSendEmailThreadUtility EmailUtility = new AutoSendEmailThreadUtility();
        /// <summary>
        /// Registers the recurring email-sending worker that dispatches pending automatic email events.
        /// </summary>
        /// <param name="xncfThreadBuilder">The thread builder receiving the scheduled worker.</param>
        public void ThreadConfig(XncfThreadBuilder xncfThreadBuilder)
        {
            xncfThreadBuilder.AddThreadInfo(new ThreadInfo(
                name: "Email 自动发送",
                intervalTime: TimeSpan.FromSeconds(3),
                task: async (app, threadInfo) =>
                {
                    EmailUtility.SetSleep(20);
                    EmailUtility.SendEventHandler(null, false);
                }
                ));
        }
    }
}

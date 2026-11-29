/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: SecurityHelper.cs
    File description: SecurityHelper related implementation

    Created by: Senparc - 20210614

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.20.12 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.20.12.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

using System;
using System.Security.Cryptography;
using System.Text;

namespace Senparc.Xncf.Swagger.Utils
{
    public class SecurityHelper
    {
        #region HMACSHA256
        /// <summary>
        /// Computes an uppercase hexadecimal HMAC-SHA256 signature for the supplied text.
        /// </summary>
        /// <param name="srcString">The UTF-8 text to sign.</param>
        /// <param name="key">The UTF-8 HMAC key.</param>
        /// <returns>The uppercase hexadecimal signature.</returns>
        public static string HMACSHA256(string srcString, string key = "Qidq_123_abc")
        {
            byte[] secrectKey = Encoding.UTF8.GetBytes(key);
            using (HMACSHA256 hmac = new HMACSHA256(secrectKey))
            {
                hmac.Initialize();

                byte[] bytes_hmac_in = Encoding.UTF8.GetBytes(srcString);
                byte[] bytes_hamc_out = hmac.ComputeHash(bytes_hmac_in);

                string str_hamc_out = BitConverter.ToString(bytes_hamc_out);
                str_hamc_out = str_hamc_out.Replace("-", "");

                return str_hamc_out;
            }
        }
        #endregion
    }
}

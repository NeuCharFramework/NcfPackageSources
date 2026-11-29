/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: IntegerExtensions.cs
    File description: IntegerExtensions related implementation

    Created by: Senparc - 20200724

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.21.3-preview5 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.21.3.2-preview6 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preivew.1 Improve source documentation, headers, and module metadata consistency.

----------------------------------------------------------------*/

namespace Senparc.Ncf.Core.Extensions
{
    public static class IntegerExtensions
    {
        /// <summary>
        /// Formats values above 999 as truncated thousands with a <c>K</c> suffix.
        /// </summary>
        /// <param name="num">The integer value to format.</param>
        /// <returns>The compact display string.</returns>
        public static string ThousandChange(this int num)
        {
            if (num > 999)
            {
                num = num / 1000;
                return num.ToString() + "K";
            }
            else
            {
                return num.ToString();
            }
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2027 Senparc

    File name: SenMapicUtility.cs
    File description: SenMapicUtility related implementation

    Created by: Senparc - 20250113

    Modified by: Senparc - 20260704
    Change description: vNext: add the standardized file header comment

    Modified by: Senparc - 20261119
    Change description: v0.4.13 Updated module behavior, localization metadata, and English source comments

    Modified by: Senparc - 20261127
    Change description: v0.4.13.2 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20270102
    Change description: Read response streams asynchronously with cancellation support.

----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Senparc.Xncf.SenMapic.Domain.SiteMap
{
    public static class SenMapicUtility
    {
        /// <summary>
        /// Returns a response stream, transparently decompressing gzip content.
        /// </summary>
        /// <param name="contentEncoding">The response content-encoding value.</param>
        /// <param name="response">The HTTP response containing the body stream.</param>
        /// <returns>The decompressed or original response stream.</returns>
        public static async Task<Stream> GetReceiveStreamAsync(
            string contentEncoding,
            HttpResponseMessage response,
            CancellationToken cancellationToken)
        {
            var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);

            if (string.Equals(contentEncoding, "gzip", StringComparison.OrdinalIgnoreCase))
            {
                return new GZipStream(responseStream, CompressionMode.Decompress);
            }

            return responseStream;
        }

        public static async Task<byte[]> ReadAllBytesAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var content = new MemoryStream();
            await stream.CopyToAsync(content, 81920, cancellationToken);
            return content.ToArray();
        }
    }
}

/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: ApiAppService.cs
    File description: XNCF template sample implementation

    Created by: Senparc - 20211226

    Modified by: Senparc - 20260726
    Change description: v1.1.0 Updated module behavior and related support.

    Modified by: Senparc - 20261119
    Change description: v1.1.15 Localized XNCF Builder tools and template surfaces

    Modified by: Senparc - 20261124
    Change description: v1.1.15 Integrated localization, tooling, and runtime improvements across the module.

    Modified by: Senparc - 20261127
    Change description: v1.1.16 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261129
    Change description: v1.0.0-preview.1 Improve source documentation, headers, and module metadata consistency.

    Modified by: Senparc - 20261206
    Change description: v1.1.17 Integrate localization, tooling, and runtime improvements across the module

----------------------------------------------------------------*/
using Senparc.CO2NET;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Exceptions;
using Template_OrgName.Xncf.Template_XncfName.Application.DTOs.Request;
using System;
using System.Threading.Tasks;


namespace Template_OrgName.Xncf.Template_XncfName.Application.AppServices
{
    public class ApiAppService : AppServiceBase
    {
        public ApiAppService(IServiceProvider serviceProvider) : base(serviceProvider)
        {
        }

        /*






         */

        /// <summary>
        /// Demonstrates exposing an application-service method as a Web API endpoint.
        /// The sample waits briefly and returns the fixed demonstration value <c>200</c>.
        /// </summary>
        /// <returns>A response containing the demonstration integer.</returns>
        [ApiBind]
        public async Task<AppResponseBase<int>> MyApi()
        {
            return await this.GetResponseAsync<int>(async (response, logger) =>
            {
                await Task.Delay(100);
                return 200;
            });
        }

        /// <summary>
        /// Demonstrates a POST application-service endpoint with a complex request,
        /// exception handling, and custom response status codes.
        /// </summary>
        /// <param name="request">The custom request whose names are included in the demonstration exception message.</param>
        /// <returns>A string response whose error handler records the thrown exception.</returns>
        /// <exception cref="NcfExceptionBase">Always thrown inside the demonstration callback to exercise exception handling.</exception>
        [ApiBind(ApiRequestMethod = ApiRequestMethod.Post)]
        public async Task<StringAppResponse> MyCustomApi(Api_MyCustomApiRequest request)
        {
            //StringAppResponse is a shorthand for AppResponseBase<string>
            return await this.GetStringResponseAsync(async (response, logger) =>
            {
                throw new NcfExceptionBase(Template_XncfNameResource.Format(
                    "Frontend.Template_XncfName.ExceptionThrowTestParametersPassedValueValue",
                    "Exception test with parameters: {0} {1}",
                    request.FirstName,
                    request.LastName));
                response.StateCode = 100;
            },
            exceptionHandler: (ex, response, logger) =>
            {
                logger.Append(Template_XncfNameResource.Format(
                    "Function.Api.ExceptionHandled",
                    "Handled exception: {0}",
                    ex.Message));
            },
            afterFunc: (response, logger) =>
            {
                if (response.Success != true)
                {
                    response.StateCode = 101;
                }
            });
        }
    }
}

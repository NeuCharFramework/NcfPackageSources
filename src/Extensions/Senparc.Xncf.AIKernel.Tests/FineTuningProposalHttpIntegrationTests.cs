using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Senparc.CO2NET;
using Senparc.CO2NET.ApiBind;
using Senparc.CO2NET.WebApi;
using Senparc.Ncf.AreaBase.Admin.Filters;
using Senparc.Ncf.Core.AppServices;
using Senparc.Ncf.Core.Authorization;
using Senparc.Ncf.Core.Config;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Core.MultiTenant;
using Senparc.Ncf.Core.WorkContext;
using Senparc.Ncf.Core.WorkContext.Provider;
using Senparc.Ncf.Repository;
using Senparc.Xncf.AIKernel.Domain.Models.FineTuning;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.OHS.Local.AppService;
using Senparc.Xncf.AreaBase.Admin.Filters;

namespace Senparc.Xncf.AIKernel.Tests;

[TestClass]
[DoNotParallelize]
public class FineTuningProposalHttpIntegrationTests
{
    [TestMethod]
    public async Task ProposalList_RequiresAuthenticationAndPreservesTenantAndOwnerScope()
    {
        Senparc.Ncf.Core.Register.TryRegisterMiniCore();
        var originalMultiTenant = SiteConfig.SenparcCoreSetting.EnableMultiTenant;
        var originalLogCacheMinutes = SiteConfig.SenparcCoreSetting.RequestTempLogCacheMinutes;
        SiteConfig.SenparcCoreSetting.EnableMultiTenant = true;
        SiteConfig.SenparcCoreSetting.RequestTempLogCacheMinutes = 0;

        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AIKernelSenparcEntities_Sqlite>()
            .UseSqlite(connection)
            .Options;
        EntitySetKeys.TryLoadSetInfo(typeof(AIKernelSenparcEntities_Sqlite));

        var tenant11Owner42 = DatasetProposal(11, 42, "tenant-11-owner-42");
        await using (var seedTenant11 = TenantContext(options, 11))
        {
            await seedTenant11.Database.EnsureCreatedAsync();
            seedTenant11.AiFineTuningDatasetProposals.AddRange(
                tenant11Owner42 = DatasetProposal(11, 42, "tenant-11-owner-42"),
                DatasetProposal(11, 84, "tenant-11-owner-84"));
            await seedTenant11.SaveChangesAsync();
        }

        await using (var seedTenant22 = TenantContext(options, 22))
        {
            seedTenant22.AiFineTuningDatasetProposals.Add(
                DatasetProposal(22, 42, "tenant-22-owner-42"));
            await seedTenant22.SaveChangesAsync();
        }

        var tenant = Tenant(11);
        await using var context = TenantContext(options, 11, tenant);

        var data = new TestDbData(context);
        var proposalService = new FineTuningDatasetProposalService(
            new RepositoryBase<AIFineTuningDatasetProposal>(data),
            new ServiceCollection().BuildServiceProvider());
        var httpContextAccessor = new HttpContextAccessor();
        var adminWorkContext = new HeaderAdminWorkContextProvider(httpContextAccessor);
        var appServiceProvider = new ServiceCollection()
            .AddSingleton<IAdminWorkContextProvider>(adminWorkContext)
            .BuildServiceProvider();
        var appService = new AIFineTuningAppService(
            appServiceProvider,
            worker: null!,
            configuration: null!,
            workerService: null!,
            workerOptions: Options.Create(new FineTuningWorkerOptions()),
            context: httpContextAccessor,
            logger: Microsoft.Extensions.Logging.Abstractions.NullLogger<AIFineTuningAppService>.Instance,
            controlPlane: null!,
            migrationService: null!,
            fileStore: null!,
            secrets: null!,
            runtime: null!,
            supervisor: null!,
            proposalService: proposalService,
            datasetProposalBuilder: null!,
            behaviorEvidenceProviders: Array.Empty<IFineTuningBehaviorEvidenceProvider>(),
            modelProposalService: null!,
            artifactValidator: null!,
            selectionPolicy: null!,
            inferenceRuntimeClient: null!,
            inferenceRuntimeOptions: Options.Create(new FineTuningInferenceRuntimeOptions()),
            canaryService: null!,
            runtimeRegistryService: null!,
            runtimeReconciliationService: null!,
            adminWorkContextProvider: adminWorkContext,
            requestTenantInfo: tenant);

        var bindings = new ApiBindInfoCollection();
        var category = typeof(AIFineTuningAppService).Assembly.GetName().Name!;
        foreach (var method in typeof(AIFineTuningAppService).GetMethods(
                     System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                 .Where(method => method.DeclaringType == typeof(AIFineTuningAppService)))
        {
            var attribute = method.GetCustomAttributes(typeof(ApiBindAttribute), true)
                .Cast<ApiBindAttribute>()
                .SingleOrDefault();
            if (attribute != null)
            {
                bindings.Add(ApiBindOn.Method, category, method, attribute);
            }
        }

        var group = bindings.GroupBy(item => item.Value.Category).Single();
        var engine = new WebApiEngine(options => options.CopyCustomAttributes = true);
        var assemblyName = "FineTuningProposalHttp_" + Guid.NewGuid().ToString("N");
        WebApiEngine.ApiAssemblyNames[group.Key] = assemblyName;

        try
        {
            Assert.IsTrue(await engine.BuildWebApi(group) > 0);
            var apiAssembly = engine.GetApiAssembly(group.Key);
            var action = apiAssembly.GetTypes()
                .SelectMany(type => type.GetMethods())
                .Single(method => method.GetCustomAttributes(
                        typeof(Microsoft.AspNetCore.Mvc.RouteAttribute), true)
                    .Cast<Microsoft.AspNetCore.Mvc.RouteAttribute>()
                    .Any(attribute => attribute.Template?.Contains(
                        "GetDatasetProposals", StringComparison.OrdinalIgnoreCase) == true));
            var route = action.GetCustomAttributes(typeof(Microsoft.AspNetCore.Mvc.RouteAttribute), true)
                .Cast<Microsoft.AspNetCore.Mvc.RouteAttribute>()
                .Select(attribute => attribute.Template)
                .Single(template => !string.IsNullOrWhiteSpace(template));
            var approveRoute = FindRoute(apiAssembly, "ApproveDatasetProposal");

            var builder = WebApplication.CreateBuilder();
            builder.WebHost.UseUrls("http://127.0.0.1:0");
            builder.Logging.ClearProviders();
            builder.Services.AddSingleton(httpContextAccessor);
            builder.Services.AddSingleton<IAdminWorkContextProvider>(adminWorkContext);
            builder.Services.AddSingleton(tenant);
            builder.Services.AddSingleton<AIFineTuningAppService>(appService);
            builder.Services.AddControllers().AddApplicationPart(apiAssembly);
            builder.Services.AddAuthentication()
                .AddScheme<AuthenticationSchemeOptions, FixtureAuthenticationHandler>(
                    AdminAuthorizeAttribute.AuthenticationScheme, _ => { })
                .AddScheme<AuthenticationSchemeOptions, FixtureAuthenticationHandler>(
                    ApiAuthorizeAttribute.JwtBearerScheme, _ => { });
            builder.Services.AddAuthorization(options =>
                options.AddPolicy(
                    NcfAuthorizationPolicyNames.AdminOnly,
                    policy => policy.RequireAuthenticatedUser()));

            await using var app = builder.Build();
            app.Use(async (httpContext, next) =>
            {
                httpContextAccessor.HttpContext = httpContext;
                var key = httpContext.Request.Headers["X-Test-Tenant"].FirstOrDefault();
                var id = key switch
                {
                    "tenant-11" => 11,
                    "tenant-22" => 22,
                    _ => 0
                };
                tenant.Id = id;
                tenant.TenantKey = key ?? "";
                tenant.TryMatch(id > 0);
                context.TenantInfo = tenant;
                await next();
            });
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            try
            {
                var address = app.Services.GetRequiredService<IServer>()
                    .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
                using var client = new HttpClient { BaseAddress = new Uri(address) };

                using var anonymous = await client.GetAsync(route);
                Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);

                client.DefaultRequestHeaders.Add("X-Test-User", "42");
                client.DefaultRequestHeaders.Add("X-Test-Tenant", "tenant-11");
                var tenant11Owner42Response = await ReadJsonAsync(await client.GetAsync(route));
                Assert.AreEqual(1, tenant11Owner42Response.GetProperty("data").GetArrayLength(),
                    tenant11Owner42Response.GetProperty("data").GetRawText());
                Assert.AreEqual(
                    "tenant-11-owner-42",
                    tenant11Owner42Response.GetProperty("data")[0].GetProperty("proposalKey").GetString());

                client.DefaultRequestHeaders.Remove("X-Test-User");
                client.DefaultRequestHeaders.Add("X-Test-User", "84");
                var tenant11Owner84Response = await ReadJsonAsync(await client.GetAsync(route));
                Assert.AreEqual(1, tenant11Owner84Response.GetProperty("data").GetArrayLength());
                Assert.AreEqual(
                    "tenant-11-owner-84",
                    tenant11Owner84Response.GetProperty("data")[0].GetProperty("proposalKey").GetString());

                client.DefaultRequestHeaders.Remove("X-Test-User");
                client.DefaultRequestHeaders.Add("X-Test-User", "84");
                var approved = await ReadJsonAsync(await client.PostAsync(
                    approveRoute + "?id=" + tenant11Owner42.Id,
                    new StringContent("")));
                Assert.AreEqual("Approved",
                    approved.GetProperty("data").GetProperty("approvalState").GetString());
                Assert.AreEqual(84,
                    approved.GetProperty("data").GetProperty("approvedByOwnerId").GetInt32());

                client.DefaultRequestHeaders.Remove("X-Test-User");
                client.DefaultRequestHeaders.Add("X-Test-User", "42");
                client.DefaultRequestHeaders.Remove("X-Test-Tenant");
                client.DefaultRequestHeaders.Add("X-Test-Tenant", "tenant-22");
                var tenant22Owner42Response = await ReadJsonAsync(await client.GetAsync(route));
                Assert.AreEqual(1, tenant22Owner42Response.GetProperty("data").GetArrayLength());
                Assert.AreEqual(
                    "tenant-22-owner-42",
                    tenant22Owner42Response.GetProperty("data")[0].GetProperty("proposalKey").GetString());

                var crossTenantApproval = await client.PostAsync(
                    approveRoute + "?id=" + tenant11Owner42.Id,
                    new StringContent(""));
                var crossTenantBody = await crossTenantApproval.Content.ReadAsStringAsync();
                Assert.AreEqual(HttpStatusCode.OK, crossTenantApproval.StatusCode, crossTenantBody);
                using var crossTenantJson = JsonDocument.Parse(crossTenantBody);
                Assert.IsFalse(crossTenantJson.RootElement.GetProperty("success").GetBoolean());
            }
            finally
            {
                await app.StopAsync();
            }
        }
        finally
        {
            WebApiEngine.ApiAssemblyNames.TryRemove(group.Key, out _);
            WebApiEngine.ApiAssemblyCollection.TryRemove(group.Key, out _);
            WebApiEngine.ApiAssemblyVersions.TryRemove(group.Key, out _);
            SiteConfig.SenparcCoreSetting.EnableMultiTenant = originalMultiTenant;
            SiteConfig.SenparcCoreSetting.RequestTempLogCacheMinutes = originalLogCacheMinutes;
        }
    }

    private static AIFineTuningDatasetProposal DatasetProposal(
        int tenantId,
        int ownerId,
        string proposalKey) =>
        new(
            proposalKey,
            tenantId,
            ownerId,
            "workspace-1",
            "revision-1",
            new string('a', 64),
            "messages-v1",
            "AwaitingApproval",
            "changeset-1",
            "{}",
            "[]",
            "user-approved",
            "default-v1",
            11,
            12,
            2,
            1,
            0,
            new string('b', 64),
            new string('c', 64),
            new string('d', 64));

    private static RequestTenantInfo Tenant(int id)
    {
        var tenant = new RequestTenantInfo { Id = id, TenantKey = $"tenant-{id}" };
        tenant.TryMatch(true);
        return tenant;
    }

    private static string FindRoute(Assembly apiAssembly, string marker)
    {
        return apiAssembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .SelectMany(method => method.GetCustomAttributes(
                    typeof(Microsoft.AspNetCore.Mvc.RouteAttribute), true)
                .Cast<Microsoft.AspNetCore.Mvc.RouteAttribute>()
                .Select(attribute => attribute.Template))
            .Single(template => !string.IsNullOrWhiteSpace(template)
                && template.Contains(marker, StringComparison.OrdinalIgnoreCase))!;
    }

    private static AIKernelSenparcEntities_Sqlite TenantContext(
        DbContextOptions<AIKernelSenparcEntities_Sqlite> options,
        int tenantId,
        RequestTenantInfo? tenant = null)
    {
        var context = new AIKernelSenparcEntities_Sqlite(options)
        {
            _enableMultiTenant = true,
            TenantInfo = tenant ?? Tenant(tenantId)
        };
        return context;
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, text);
        using var document = JsonDocument.Parse(text);
        Assert.IsTrue(document.RootElement.GetProperty("success").GetBoolean(), text);
        return document.RootElement.Clone();
    }

    private sealed class HeaderAdminWorkContextProvider(
        IHttpContextAccessor httpContextAccessor) : IAdminWorkContextProvider
    {
        public AdminWorkContext GetAdminWorkContext()
        {
            var value = httpContextAccessor.HttpContext?.Request.Headers["X-Test-User"]
                .FirstOrDefault();
            return new AdminWorkContext
            {
                AdminUserId = int.TryParse(value, out var id) ? id : 0,
                UserName = value ?? ""
            };
        }
    }

    private sealed class FixtureAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var value = Request.Headers["X-Test-User"].FirstOrDefault();
            if (!int.TryParse(value, out var userId) || userId <= 0)
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim(ClaimTypes.Name, $"admin-{userId}"),
                    new Claim(ClaimTypes.Role, "administrator")
                },
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }

    private sealed class TestDbData(DbContext context) : NcfDbData
    {
        public override DbContext BaseDataContext => context;
        public override void CloseConnection() { }
    }
}

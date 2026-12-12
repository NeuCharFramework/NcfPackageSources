using System.Linq.Expressions;
using System.Reflection;
using AutoMapper;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Senparc.AI;
using Senparc.AI.AgentKernel;
using Senparc.AI.Entities;
using Senparc.Ncf.Core.Cache;
using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Exceptions;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.XncfBase;
using Senparc.Xncf.AIKernel.Domain.Models;
using Senparc.Xncf.AIKernel.Domain.Models.DatabaseModel.Dto;
using Senparc.Xncf.AIKernel.Domain.Services;
using Senparc.Xncf.AIKernel.Models;
using Senparc.Xncf.AIKernel.OHS.Local.PL;
using Senparc.Xncf.NeuCharChat.Domain.Services;

namespace Senparc.Xncf.NeuCharChat.Tests.Domain.Services;

[TestClass]
[DoNotParallelize]
public class NeuCharChatAiSettingTests : TestBase
{
    [TestMethod]
    public async Task SelectedModel_DoesNotRequireDefaultSetting()
    {
        var settingProperty = typeof(Senparc.AI.Config).GetProperty(nameof(Senparc.AI.Config.SenparcAiSetting))!;
        var originalSetting = settingProperty.GetValue(null);
        var originalRegisters = XncfRegisterManager.RegisterList;
        try
        {
            var register = originalRegisters.Single(item => item.Name == "Senparc.Xncf.AIKernel");
            XncfRegisterManager.RegisterList = [register];

            var model = new AIModel("deployment", "http://localhost:8092", AiPlatform.FastAPI,
                "", "", "", "note", 0, "chosen", "test-model", ConfigModelType.Chat);
            var mapper = new Mock<IMapper>();
            mapper.Setup(item => item.Map<AIModelDto>(model)).Returns(new AIModelDto(model));
            using var modelProvider = new ServiceCollection().AddSingleton(mapper.Object).BuildServiceProvider();
            var modelService = new Mock<AIModelService>(null!, modelProvider);
            modelService.Setup(item => item.GetObjectAsync(It.IsAny<Expression<Func<AIModel, bool>>>(), It.IsAny<string[]>()))
                .ReturnsAsync(model);
            var cache = new Mock<FullXncfModuleCache>(null!);
            cache.Setup(item => item.GetObjectAsync("Senparc.Xncf.AIKernel"))
                .ReturnsAsync(new FullXncfModule { State = XncfModules_State.开放 });
            using var provider = new ServiceCollection()
                .AddSingleton(modelService.Object)
                .AddSingleton(cache.Object)
                .BuildServiceProvider();
            var service = new NeuCharChatAiService(null!, null!, null!, null!, provider, null!);

            foreach (var defaultSetting in new SenparcAiSetting?[] { null, new() { AiPlatform = AiPlatform.UnSet } })
            {
                settingProperty.SetValue(null, defaultSetting);
                var (setting, identifier) = await ResolveAsync(service, 1);
                Assert.AreEqual(AiPlatform.FastAPI, setting.AiPlatform);
                Assert.AreEqual("test-model", setting.FastAPIKeys.ModelName.Chat);
                Assert.AreEqual("chosen [FastAPI:test-model]", identifier);
            }
        }
        finally
        {
            settingProperty.SetValue(null, originalSetting);
            XncfRegisterManager.RegisterList = originalRegisters;
        }
    }

    [TestMethod]
    public async Task OutputLimit_UsesConfiguredModelLimitAndTreatsZeroAsUnspecified()
    {
        var model = new AIModel("deployment", "http://localhost", AiPlatform.FastAPI,
            "", "", "", "", 8192, "model", "test-model", ConfigModelType.Chat);
        var modelService = new Mock<AIModelService>(null!, new ServiceCollection().BuildServiceProvider());
        modelService.Setup(item => item.GetObjectAsync(It.IsAny<Expression<Func<AIModel, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync(() => model);
        using var provider = new ServiceCollection().AddSingleton(modelService.Object).BuildServiceProvider();
        var service = new NeuCharChatAiService(null!, null!, null!, null!, provider, NullLogger<NeuCharChatAiService>.Instance);
        var method = typeof(NeuCharChatAiService).GetMethod("ResolveOutputTokenLimitAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

        async Task<int> Resolve(int modelId, int requested) =>
            await (Task<int>)method.Invoke(service, [modelId, requested])!;

        Assert.AreEqual(8192, await Resolve(1, 32000));
        Assert.AreEqual(4000, await Resolve(1, 4000));
        Assert.AreEqual(32000, await Resolve(0, 32000));
        model = new AIModel("deployment", "http://localhost", AiPlatform.FastAPI,
            "", "", "", "", 0, "model", "test-model", ConfigModelType.Chat);
        Assert.AreEqual(32000, await Resolve(1, 32000));
    }

    [TestMethod]
    public async Task HarnessContext_UsesConfiguredWindowAndRejectsImpossibleOutput()
    {
        var model = new AIModel(new AIModel_CreateOrEditRequest
        {
            Alias = "model", ModelId = "test-model", AiPlatform = AiPlatform.FastAPI,
            ConfigModelType = ConfigModelType.Chat,
            CapabilityProfileJson = """{"contextWindowTokens":65536}"""
        });
        var modelService = new Mock<AIModelService>(null!, new ServiceCollection().BuildServiceProvider());
        modelService.Setup(item => item.GetObjectAsync(It.IsAny<Expression<Func<AIModel, bool>>>(), It.IsAny<string[]>()))
            .ReturnsAsync(model);
        using var provider = new ServiceCollection().AddSingleton(modelService.Object).BuildServiceProvider();
        var service = new NeuCharChatAiService(null!, null!, null!, null!, provider, NullLogger<NeuCharChatAiService>.Instance);
        var method = typeof(NeuCharChatAiService).GetMethod("ResolveHarnessContextWindowAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;

        Task<int> Resolve(int output) => (Task<int>)method.Invoke(service, [1, output])!;

        Assert.AreEqual(65536, await Resolve(32000));
        await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => Resolve(65536));
    }

    [TestMethod]
    public async Task DefaultModel_StillRequiresConfiguredPlatform()
    {
        var settingProperty = typeof(Senparc.AI.Config).GetProperty(nameof(Senparc.AI.Config.SenparcAiSetting))!;
        var originalSetting = settingProperty.GetValue(null);
        try
        {
            using var provider = new ServiceCollection().BuildServiceProvider();
            var service = new NeuCharChatAiService(null!, null!, null!, null!, provider, null!);
            settingProperty.SetValue(null, null);
            var missing = await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => ResolveAsync(service, 0));
            StringAssert.Contains(missing.Message, "未读取到 SenparcAiSetting");

            settingProperty.SetValue(null, new SenparcAiSetting { AiPlatform = AiPlatform.UnSet });
            var unset = await Assert.ThrowsExceptionAsync<NcfExceptionBase>(() => ResolveAsync(service, 0));
            StringAssert.Contains(unset.Message, "AiPlatform 仍为 UnSet");

            var configured = new SenparcAiSetting { AiPlatform = AiPlatform.FastAPI };
            settingProperty.SetValue(null, configured);
            var (setting, _) = await ResolveAsync(service, 0);
            Assert.AreSame(configured, setting);
        }
        finally
        {
            settingProperty.SetValue(null, originalSetting);
        }
    }

    private static Task<(SenparcAiSetting setting, string modelIdentifier)> ResolveAsync(
        NeuCharChatAiService service, int modelId)
    {
        var method = typeof(NeuCharChatAiService).GetMethod("ResolveChatSettingAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (Task<(SenparcAiSetting, string)>)method.Invoke(service, [modelId])!;
    }
}

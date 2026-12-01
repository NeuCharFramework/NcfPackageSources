using Microsoft.Extensions.DependencyInjection;
using Senparc.Ncf.UnitTestExtension;

namespace Senparc.Xncf.NeuChar.Tests;

public class TestBase : BaseNcfUnitTest
{
    public TestBase() : base()
    {
    }

    public TestBase(Action<IServiceCollection> servicesRegister)
        : base(servicesRegister)
    {
    }
}

using System.Net;
using Microsoft.AspNetCore.Http;
using Senparc.Xncf.MCP.Domain.Services;

namespace Senparc.Areas.Admin.Tests.Domain.Services;

[TestClass]
public class McpEndpointUrlPolicyTests
{
    [TestMethod]
    public async Task ProductionPolicy_RejectsLoopbackPrivateAndMetadataAddresses()
    {
        var policy = new McpEndpointUrlPolicy();

        Assert.IsFalse((await policy.ValidateAsync("http://localhost:5080/mcp")).Allowed);
        Assert.IsFalse((await policy.ValidateAsync("http://127.0.0.1:5080/mcp")).Allowed);
        Assert.IsFalse((await policy.ValidateAsync("http://169.254.169.254/latest/meta-data")).Allowed);
        Assert.IsFalse((await policy.ValidateAsync("http://10.0.0.1/mcp")).Allowed);
    }

    [TestMethod]
    public async Task LocalRequest_AllowsLoopbackButStillRejectsPrivateAndMetadataAddresses()
    {
        var policy = new McpEndpointUrlPolicy(CreateLocalHttpContextAccessor());

        Assert.IsTrue((await policy.ValidateAsync("http://localhost:5080/mcp")).Allowed);
        Assert.IsTrue((await policy.ValidateAsync("http://127.0.0.1:5080/mcp")).Allowed);
        Assert.IsFalse((await policy.ValidateAsync("http://10.0.0.1/mcp")).Allowed);
        Assert.IsFalse((await policy.ValidateAsync("http://169.254.169.254/latest/meta-data")).Allowed);
    }

    [TestMethod]
    public void RemoteRequest_CannotUseLocalHostToEnableLoopback()
    {
        var context = new DefaultHttpContext
        {
            Connection =
            {
                RemoteIpAddress = IPAddress.Parse("203.0.113.10")
            }
        };
        context.Request.Host = new HostString("localhost");
        var policy = new McpEndpointUrlPolicy(new HttpContextAccessor { HttpContext = context });

        var result = policy.ValidateSyntax("http://127.0.0.1:5080/mcp");

        Assert.IsFalse(result.Allowed);
    }

    [TestMethod]
    public void SyntaxPolicy_RejectsEmbeddedCredentials()
    {
        var policy = new McpEndpointUrlPolicy();

        var result = policy.ValidateSyntax("https://user:password@example.com/mcp");

        Assert.IsFalse(result.Allowed);
        StringAssert.Contains(result.ErrorMessage, "MCP");
    }

    private static HttpContextAccessor CreateLocalHttpContextAccessor()
    {
        var context = new DefaultHttpContext
        {
            Connection =
            {
                RemoteIpAddress = IPAddress.Loopback
            }
        };
        context.Request.Host = new HostString("localhost");

        return new HttpContextAccessor { HttpContext = context };
    }
}

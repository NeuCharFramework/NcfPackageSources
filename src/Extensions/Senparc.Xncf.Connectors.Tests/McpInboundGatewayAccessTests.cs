/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: McpInboundGatewayAccessTests.cs
    File description: inbound NCF MCP gateway enablement and token rules

----------------------------------------------------------------*/

using Senparc.Xncf.MCP.Domain.Services;

namespace Senparc.Xncf.Connectors.Tests;

[TestClass]
public class McpInboundGatewayAccessTests
{
    [TestMethod]
    public void DefaultStateIsDisabled()
    {
        var decision = McpInboundGatewayAccess.Evaluate(
            enabled: false,
            storedTokenHash: "abc",
            presentedToken: "secret");

        Assert.AreEqual(McpInboundGatewayDecision.NotFound, decision);
    }

    [TestMethod]
    public void EnabledGatewayRejectsMissingOrWrongToken()
    {
        var hash = McpInboundGatewayAccess.HashToken("correct-token");

        Assert.AreEqual(
            McpInboundGatewayDecision.Unauthorized,
            McpInboundGatewayAccess.Evaluate(true, hash, null));
        Assert.AreEqual(
            McpInboundGatewayDecision.Unauthorized,
            McpInboundGatewayAccess.Evaluate(true, hash, "wrong-token"));
    }

    [TestMethod]
    public void EnabledGatewayAcceptsMatchingBearerToken()
    {
        const string token = "ncf-mcp-token-value";
        var hash = McpInboundGatewayAccess.HashToken(token);

        Assert.AreEqual(
            McpInboundGatewayDecision.Allow,
            McpInboundGatewayAccess.Evaluate(true, hash, token));
        Assert.AreEqual(token, McpInboundGatewayAccess.ReadBearerToken("Bearer " + token));
        Assert.IsTrue(McpInboundGatewayAccess.IsInboundPath("/mcp-ncf"));
        Assert.IsTrue(McpInboundGatewayAccess.IsInboundPath("/mcp-ncf/sse"));
        Assert.IsFalse(McpInboundGatewayAccess.IsInboundPath("/mcp-senparc-xncf-mcp"));
    }

    [TestMethod]
    public void GeneratedTokensAreUniqueAndLongEnough()
    {
        var first = McpInboundGatewayAccess.CreateToken();
        var second = McpInboundGatewayAccess.CreateToken();

        Assert.AreNotEqual(first, second);
        Assert.IsTrue(first.Length >= 32);
        Assert.AreNotEqual(first, McpInboundGatewayAccess.HashToken(first));
    }
}

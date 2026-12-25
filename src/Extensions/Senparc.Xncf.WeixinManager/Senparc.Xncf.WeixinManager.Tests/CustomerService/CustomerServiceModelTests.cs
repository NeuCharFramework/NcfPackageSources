using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.CustomerService;

[TestClass]
public class CustomerServiceModelTests
{
    [TestMethod]
    public void Conversation_AssignmentAndUnreadState_AreTracked()
    {
        var conversation = new WeixinCustomerServiceConversation(7, "openid-1");

        conversation.RecordMessage("hello", fromUser: true);
        conversation.AssignTo(42);
        conversation.MarkRead();
        conversation.Close();

        Assert.AreEqual("openid-1", conversation.OpenId);
        Assert.AreEqual(42, conversation.AssignedAdminUserId);
        Assert.AreEqual(0, conversation.UnreadCount);
        Assert.AreEqual("closed", conversation.Status);
        Assert.IsNotNull(conversation.ClosedAt);
    }

    [TestMethod]
    public void Conversation_ReopenClearsClosedAt()
    {
        var conversation = new WeixinCustomerServiceConversation(7, "openid-1");

        conversation.Close();
        conversation.Reopen();

        Assert.AreEqual("open", conversation.Status);
        Assert.IsNull(conversation.ClosedAt);
    }

    [TestMethod]
    public void Message_TransitionsToSentOrFailed()
    {
        var message = new WeixinCustomerServiceMessage(
            conversationId: 1,
            mpAccountId: 7,
            openId: "openid-1",
            direction: "outbound",
            messageType: "text",
            content: "hello",
            operatorAdminUserId: 42);

        message.MarkSent("remote-1");
        Assert.AreEqual("sent", message.Status);
        Assert.AreEqual("remote-1", message.RemoteMessageId);

        message.MarkFailed("expired");
        Assert.AreEqual("failed", message.Status);
        Assert.AreEqual("expired", message.ErrorMessage);
    }
}

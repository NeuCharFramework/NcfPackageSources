using Senparc.Areas.Admin.Domain.Models.DatabaseModel;

namespace Senparc.Areas.Admin.Tests.Domain.Services;

[TestClass]
public class AdminInboxMessageTests
{
    [TestMethod]
    public void Message_NormalizesSeverityAndCanBeReadOnce()
    {
        var message = new AdminInboxMessage(
            tenantId: 11,
            recipientAdminUserId: 42,
            category: "changeset-outcome",
            subject: "Approved",
            body: "Continue publishing.",
            detailUrl: "/Admin/NeuCharPivot/Editor",
            sourceType: "ChangeSet",
            sourceId: "change-set-1",
            severity: "error");

        Assert.IsFalse(message.IsRead);
        Assert.AreEqual("danger", message.Severity);

        message.MarkRead();
        var firstReadAt = message.ReadAt;
        message.MarkRead();

        Assert.IsTrue(message.IsRead);
        Assert.IsNotNull(firstReadAt);
        Assert.AreEqual(firstReadAt, message.ReadAt);
    }
}

using Senparc.Areas.Admin.Domain.Models.DatabaseModel;

namespace Senparc.Areas.Admin.Tests.Domain.Services;

[TestClass]
public class NeuCharPivotPagePersistenceTests
{
    [TestMethod]
    public void Page_StoresOwnerAndNormalizesPageKey()
    {
        var page = new NeuCharPivotPage(" / Orders ", " Orders ", 42);

        Assert.AreEqual("orders", page.PageKey);
        Assert.AreEqual("Orders", page.Name);
        Assert.AreEqual(42, page.AdminUserId);
        Assert.AreEqual(0, page.CurrentRevision);
        Assert.IsNull(page.PublishedRevisionId);
        Assert.IsTrue(page.IsEnabled);
    }

    [TestMethod]
    public void Revision_StartsAsDraftAndRetainsImmutableDefinition()
    {
        var changeSetId = Guid.NewGuid();
        var revision = new NeuCharPivotPageRevision(
            pageId: 7,
            revision: 1,
            schemaVersion: 1,
            definitionJson: " {\"nodes\":[]} ",
            adminUserId: 42,
            changeSetId: changeSetId);

        Assert.AreEqual(7, revision.PageId);
        Assert.AreEqual(1, revision.Revision);
        Assert.AreEqual("{\"nodes\":[]}", revision.DefinitionJson);
        Assert.AreEqual(NeuCharPivotPageRevisionStatus.Draft, revision.Status);
        Assert.AreEqual(42, revision.AdminUserId);
        Assert.AreEqual(changeSetId, revision.ChangeSetId);

        revision.MarkPublished();
        Assert.AreEqual(NeuCharPivotPageRevisionStatus.Published, revision.Status);
        revision.MarkRetired();
        Assert.AreEqual(NeuCharPivotPageRevisionStatus.Retired, revision.Status);
    }

    [TestMethod]
    public void Page_RevisionAndPublishStateRequirePositiveValues()
    {
        var page = new NeuCharPivotPage("orders", "Orders", 42);
        page.AdvanceRevision();
        page.SetPublishedRevision(9);

        Assert.AreEqual(1, page.CurrentRevision);
        Assert.AreEqual(9, page.PublishedRevisionId);
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => page.SetPublishedRevision(0));
        Assert.ThrowsException<ArgumentException>(() =>
            new NeuCharPivotPageRevision(7, 1, 1, " ", 42));
    }
}

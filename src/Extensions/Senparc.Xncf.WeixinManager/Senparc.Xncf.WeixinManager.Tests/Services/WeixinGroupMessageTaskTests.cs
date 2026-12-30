using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinGroupMessageTaskTests
    {
        [TestMethod]
        public void RecordRemoteStatusStoresOfficialStatusAndClearsOldError()
        {
            var task = new WeixinGroupMessageTask(
                12, "Daily", "tag", "7", "mpnews", "media-1", "admin");
            task.MarkFailed("temporary submit failure");

            task.RecordRemoteStatus("SEND_SUCCESS");

            Assert.AreEqual("SEND_SUCCESS", task.Status);
            Assert.IsNull(task.ErrorMessage);
        }

        [TestMethod]
        public void RecordRemoteStatusRejectsMissingOrOversizedProviderStatus()
        {
            var task = new WeixinGroupMessageTask(
                12, "Daily", "tag", "7", "mpnews", "media-1", "admin");

            Assert.ThrowsException<ArgumentException>(
                () => task.RecordRemoteStatus(" "));
            Assert.ThrowsException<ArgumentOutOfRangeException>(
                () => task.RecordRemoteStatus(new string('x', 31)));
        }
    }
}

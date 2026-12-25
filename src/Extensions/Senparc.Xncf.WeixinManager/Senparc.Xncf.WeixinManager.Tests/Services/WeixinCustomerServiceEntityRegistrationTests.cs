using Microsoft.VisualStudio.TestTools.UnitTesting;
using Senparc.Ncf.Core.Models;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using Senparc.Xncf.WeixinManager.Domain.Models.MultipleDatabase;

namespace Senparc.Xncf.WeixinManager.Tests.Services
{
    [TestClass]
    public class WeixinCustomerServiceEntityRegistrationTests
    {
        [TestMethod]
        public void SqliteContext_ExposesCustomerServiceEntitiesToNcfRepositoryDiscovery()
        {
            EntitySetKeys.TryLoadSetInfo(typeof(WeixinSenparcEntities_Sqlite));
            var keys = EntitySetKeys.GetEntitySetInfo(typeof(WeixinSenparcEntities_Sqlite));

            Assert.IsTrue(keys.ContainsKey(typeof(WeixinCustomerServiceConversation)));
            Assert.IsTrue(keys.ContainsKey(typeof(WeixinCustomerServiceMessage)));
            Assert.AreEqual(
                nameof(WeixinSenparcEntities.WeixinCustomerServiceConversations),
                keys[typeof(WeixinCustomerServiceConversation)].SetName);
            Assert.AreEqual(
                nameof(WeixinSenparcEntities.WeixinCustomerServiceMessages),
                keys[typeof(WeixinCustomerServiceMessage)].SetName);
        }
    }
}

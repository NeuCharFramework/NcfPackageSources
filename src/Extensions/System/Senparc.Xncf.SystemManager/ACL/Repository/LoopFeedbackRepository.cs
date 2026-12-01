using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Xncf.SystemManager.Domain.DatabaseModel;

namespace Senparc.Xncf.SystemManager.ACL.Repository;

public interface ILoopFeedbackRepository : IRepositoryBase<LoopFeedback> { }

public sealed class LoopFeedbackRepository : RepositoryBase<LoopFeedback>, ILoopFeedbackRepository
{
    public LoopFeedbackRepository(INcfDbData ncfDbData) : base(ncfDbData) { }
}

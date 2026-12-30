/*----------------------------------------------------------------

    Copyright (C) 2026 Senparc

    File name: WeixinAuditLogService.cs
    File description: Provides weixin audit log service behavior for the module.

    Created by: Senparc - 20261217

    Modified by: Senparc - 20261218
    Change description: v1.1.0-preview.8 Add Weixin menu and page navigation management.

----------------------------------------------------------------*/

using Senparc.Ncf.Core.Enums;
using Senparc.Ncf.Core.Models;
using Senparc.Ncf.Repository;
using Senparc.Ncf.Service;
using Senparc.Weixin;
using Senparc.Xncf.WeixinManager.Domain.Models.DatabaseModel;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Senparc.Xncf.WeixinManager.Domain.Services
{
    public class WeixinAuditLogService : ServiceBase<WeixinAuditLog>, IServiceBase<WeixinAuditLog>
    {
        public WeixinAuditLogService(IRepositoryBase<WeixinAuditLog> repo, IServiceProvider serviceProvider)
            : base(repo, serviceProvider)
        {
        }

        public async Task RecordAsync(int accountId, PlatformType platformType, string operatorName,
            string action, bool success, string detail = null, string errorCode = null)
        {
            await SaveObjectAsync(WeixinAuditLog.Create(accountId, platformType, operatorName,
                action, success, detail, errorCode)).ConfigureAwait(false);
        }

        public async Task<PagedList<WeixinAuditLog>> SearchAsync(int pageIndex, int pageSize,
            int? accountId, PlatformType? platformType, string action, bool? success)
        {
            var where = ExpressionWhereBuilder<WeixinAuditLog>.Create()
                .When(accountId.HasValue, z => z.AccountId == accountId.Value)
                .When(platformType.HasValue, z => z.PlatformType == platformType.Value)
                .When(!string.IsNullOrWhiteSpace(action), z => z.Action.Contains(action.Trim()))
                .When(success.HasValue, z => z.Success == success.Value)
                .Build();
            return await GetObjectListAsync(pageIndex, pageSize, where, z => z.Id,
                OrderingType.Descending).ConfigureAwait(false);
        }
    }

    internal sealed class ExpressionWhereBuilder<T>
    {
        private System.Linq.Expressions.Expression<Func<T, bool>> _where;

        private ExpressionWhereBuilder() { }
        public static ExpressionWhereBuilder<T> Create()
        {
            var builder = new ExpressionWhereBuilder<T>();
            builder._where = z => true;
            return builder;
        }
        public ExpressionWhereBuilder<T> When(bool condition, System.Linq.Expressions.Expression<Func<T, bool>> predicate)
        {
            if (condition)
            {
                _where = Combine(_where, predicate);
            }
            return this;
        }
        public System.Linq.Expressions.Expression<Func<T, bool>> Build() => _where;
        private static System.Linq.Expressions.Expression<Func<T, bool>> Combine(
            System.Linq.Expressions.Expression<Func<T, bool>> left,
            System.Linq.Expressions.Expression<Func<T, bool>> right)
        {
            var parameter = System.Linq.Expressions.Expression.Parameter(typeof(T), "z");
            var leftBody = new ReplaceParameterVisitor(parameter).Visit(left.Body);
            var rightBody = new ReplaceParameterVisitor(parameter).Visit(right.Body);
            return System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(
                System.Linq.Expressions.Expression.AndAlso(leftBody, rightBody), parameter);
        }
        private sealed class ReplaceParameterVisitor : System.Linq.Expressions.ExpressionVisitor
        {
            private readonly System.Linq.Expressions.ParameterExpression _parameter;
            public ReplaceParameterVisitor(System.Linq.Expressions.ParameterExpression parameter) => _parameter = parameter;
            protected override System.Linq.Expressions.Expression VisitParameter(System.Linq.Expressions.ParameterExpression node) => _parameter;
        }
    }
}

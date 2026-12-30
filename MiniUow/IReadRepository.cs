//-----------------------------------------------------------------------
// <copyright file="IReadRepository.cs">
// Copyright (c) CanhHungIT. All rights reserved.
// https://www.nuget.org/packages/MiniUow/
// </copyright>
//-----------------------------------------------------------------------

using Microsoft.EntityFrameworkCore.Query;
using MiniUow.Paging;
using System;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace MiniUow
{
    public interface IReadRepository<T> where T : class
    {
        #region Average

        decimal Average(Expression<Func<T, bool>> predicate = null, Expression<Func<T, decimal>> selector = null);

        Task<decimal> AverageAsync(Expression<Func<T, bool>> predicate = null, Expression<Func<T, decimal>> selector = null, CancellationToken cancellationToken = default);

        #endregion Average

        #region Any

        bool Any(Expression<Func<T, bool>> predicate = null);

        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate = null, CancellationToken cancellationToken = default);

        #endregion Any

        #region Count

        int Count(Expression<Func<T, bool>> predicate = null);

        Task<int> CountAsync(Expression<Func<T, bool>> predicate = null, CancellationToken cancellationToken = default);

        #endregion Count

        #region Exists

        bool Exists(Expression<Func<T, bool>> selector = null);

        Task<bool> ExistsAsync(Expression<Func<T, bool>> selector = null, CancellationToken cancellationToken = default);

        #endregion Exists

        #region Find

        T Find(params object[] keyValues);

        Task<T> FindAsync(params object[] keyValues);

        Task<T> FindAsync(object[] keyValues, CancellationToken cancellationToken);

        #endregion Find

        #region FirstOrDefault

        TResult FirstOrDefault<TResult>(Expression<Func<T, TResult>> selector,
                                      Expression<Func<T, bool>> predicate = null,
                                      Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                      Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                      bool disableTracking = true,
                                      bool ignoreQueryFilters = false);

        T FirstOrDefault(Expression<Func<T, bool>> predicate = null,
                       Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                       Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                       bool disableTracking = true,
                       bool ignoreQueryFilters = false);

        T FirstOrDefault(string predicate = null,
                       string orderBy = null,
                       Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                       bool disableTracking = true,
                       bool ignoreQueryFilters = false,
                       object[] predicateArgs = null);

        Task<T> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate = null,
                                    Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                    Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                    bool disableTracking = true,
                                    bool ignoreQueryFilters = false,
                                    CancellationToken cancellationToken = default);

        TResult FirstOrDefault<TResult>(Expression<Func<T, TResult>> selector,
                                      string predicate = null,
                                      string orderBy = null,
                                      Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                      bool disableTracking = true,
                                      bool ignoreQueryFilters = false,
                                      object[] predicateArgs = null);

        Task<TResult> FirstOrDefaultAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                 string predicate = null,
                                                 string orderBy = null,
                                                 Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                 bool disableTracking = true,
                                                 bool ignoreQueryFilters = false,
                                                 object[] predicateArgs = null,
                                                 CancellationToken cancellationToken = default);

        Task<T> FirstOrDefaultAsync(string predicate = null,
                                    string orderBy = null,
                                    Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                    bool disableTracking = true,
                                    bool ignoreQueryFilters = false,
                                    object[] predicateArgs = null,
                                    CancellationToken cancellationToken = default);

        Task<TResult> FirstOrDefaultAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                 Expression<Func<T, bool>> predicate = null,
                                                 Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                                 Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                 bool disableTracking = true,
                                                 bool ignoreQueryFilters = false,
                                                 CancellationToken cancellationToken = default);

        #endregion FirstOrDefault

        #region GetAll

        IQueryable<T> GetAll(Expression<Func<T, bool>> predicate = null,
                             Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                             Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                             bool disableTracking = true,
                             bool ignoreQueryFilters = false);

        IQueryable<T> GetAll(string predicate = null,
                             string orderBy = null,
                             Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                             bool disableTracking = true,
                             bool ignoreQueryFilters = false,
                             object[] predicateArgs = null);

        IQueryable<TResult> GetAll<TResult>(Expression<Func<T, TResult>> selector,
                                          Expression<Func<T, bool>> predicate = null,
                                          Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                          Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                          bool disableTracking = true,
                                          bool ignoreQueryFilters = false);

        IQueryable<TResult> GetAll<TResult>(Expression<Func<T, TResult>> selector,
                                          string predicate = null,
                                          string orderBy = null,
                                          Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                          bool disableTracking = true,
                                          bool ignoreQueryFilters = false,
                                          object[] predicateArgs = null);

        Task<IQueryable<T>> GetAllAsync(Expression<Func<T, bool>> predicate = null,
                                        Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                        Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                        bool disableTracking = true,
                                        bool ignoreQueryFilters = false);

        Task<IQueryable<T>> GetAllAsync(string predicate = null,
                                        string orderBy = null,
                                        Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                        bool disableTracking = true,
                                        bool ignoreQueryFilters = false,
                                        object[] predicateArgs = null);

        Task<IQueryable<TResult>> GetAllAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                     Expression<Func<T, bool>> predicate = null,
                                                     Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                                     Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                     bool disableTracking = true,
                                                     bool ignoreQueryFilters = false);

        Task<IQueryable<TResult>> GetAllAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                     string predicate = null,
                                                     string orderBy = null,
                                                     Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                     bool disableTracking = true,
                                                     bool ignoreQueryFilters = false,
                                                     object[] predicateArgs = null);

        #endregion GetAll

        #region GetPagedList

        IPaginate<T> GetPagedList(Expression<Func<T, bool>> predicate = null,
                                  Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                  Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                  int index = 0,
                                  int size = 20,
                                  bool disableTracking = true,
                                  bool ignoreQueryFilters = false);

        IPaginate<T> GetPagedList(string predicate = null,
                                  string orderBy = null,
                                  Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                  int index = 0,
                                  int size = 20,
                                  bool disableTracking = true,
                                  bool ignoreQueryFilters = false,
                                  object[] predicateArgs = null);

        IPaginate<TResult> GetPagedList<TResult>(Expression<Func<T, TResult>> selector,
                                               Expression<Func<T, bool>> predicate = null,
                                               Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                               Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                               int index = 0,
                                               int size = 20,
                                               bool disableTracking = true,
                                               bool ignoreQueryFilters = false);

        Task<IPaginate<T>> GetPagedListAsync(string predicate = null,
                                             string orderBy = null,
                                             Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                             int index = 0,
                                             int size = 20,
                                             bool disableTracking = true,
                                             CancellationToken cancellationToken = default,
                                             bool ignoreQueryFilters = false,
                                             object[] predicateArgs = null);

        Task<IPaginate<T>> GetPagedListAsync(Expression<Func<T, bool>> predicate = null,
                                             Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                             Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                             int index = 0,
                                             int size = 20,
                                             bool disableTracking = true,
                                             CancellationToken cancellationToken = default,
                                             bool ignoreQueryFilters = false);

        IPaginate<TResult> GetPagedList<TResult>(Expression<Func<T, TResult>> selector,
                                               string predicate = null,
                                               string orderBy = null,
                                               Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                               int index = 0,
                                               int size = 20,
                                               bool disableTracking = true,
                                               bool ignoreQueryFilters = false,
                                               object[] predicateArgs = null);

        Task<IPaginate<TResult>> GetPagedListAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                          Expression<Func<T, bool>> predicate = null,
                                                          Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                                                          Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                          int pageIndex = 0,
                                                          int pageSize = 20,
                                                          bool disableTracking = true,
                                                          CancellationToken cancellationToken = default,
                                                          bool ignoreQueryFilters = false);

        Task<IPaginate<TResult>> GetPagedListAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                          string predicate = null,
                                                          string orderBy = null,
                                                          Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                                                          int pageIndex = 0,
                                                          int pageSize = 20,
                                                          bool disableTracking = true,
                                                          CancellationToken cancellationToken = default,
                                                          bool ignoreQueryFilters = false,
                                                          object[] predicateArgs = null);

        #endregion GetPagedList

        #region LongCount

        long LongCount(Expression<Func<T, bool>> predicate = null);

        Task<long> LongCountAsync(Expression<Func<T, bool>> predicate = null, CancellationToken cancellationToken = default);

        #endregion LongCount

        #region Max

        TEntity Max<TEntity>(Expression<Func<T, bool>> predicate = null, Expression<Func<T, TEntity>> selector = null);

        Task<TEntity> MaxAsync<TEntity>(Expression<Func<T, bool>> predicate = null, Expression<Func<T, TEntity>> selector = null, CancellationToken cancellationToken = default);

        #endregion Max

        #region Min

        TEntity Min<TEntity>(Expression<Func<T, bool>> predicate = null, Expression<Func<T, TEntity>> selector = null);

        Task<TEntity> MinAsync<TEntity>(Expression<Func<T, bool>> predicate = null, Expression<Func<T, TEntity>> selector = null, CancellationToken cancellationToken = default);

        #endregion Min

        #region Query

        IQueryable<T> Query(string sql, params object[] parameters);

        #endregion Query

        #region Single

        T Single(Expression<Func<T, bool>> predicate = null,
                 Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                 Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                 bool disableTracking = true,
                 bool ignoreQueryFilters = false);

        Task<T> SingleAsync(Expression<Func<T, bool>> predicate = null,
                            Func<IQueryable<T>, IOrderedQueryable<T>> orderBy = null,
                            Func<IQueryable<T>, IIncludableQueryable<T, object>> include = null,
                            bool disableTracking = true,
                            bool ignoreQueryFilters = false,
                            CancellationToken cancellationToken = default);

        #endregion Single

        #region Sum

        decimal Sum(Expression<Func<T, bool>> predicate = null, Expression<Func<T, decimal>> selector = null);

        Task<decimal> SumAsync(Expression<Func<T, bool>> predicate = null, Expression<Func<T, decimal>> selector = null, CancellationToken cancellationToken = default);

        #endregion Sum
    }
}

//-----------------------------------------------------------------------
// <copyright>
// Copyright (c) CanhHungIT. All rights reserved.
// https://www.nuget.org/packages/MiniUow/
// </copyright>
//-----------------------------------------------------------------------

using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace MiniUow
{
    public class Repository<T> : BaseRepository<T>, IRepository<T> where T : class
    {
        public Repository(DbContext context) : base(context)
        {
        }

        public virtual int ExecuteSqlCommand(string sql, params object[] parameters) =>
            _dbContext.Database.ExecuteSqlRaw(sql, parameters ?? Array.Empty<object>());

        public virtual async Task<int> ExecuteSqlCommandAsync(string sql, CancellationToken cancellationToken = default) =>
            await _dbContext.Database.ExecuteSqlRawAsync(sql, cancellationToken).ConfigureAwait(false);

        public virtual async Task<int> ExecuteSqlCommandAsync(
            string sql,
            IEnumerable<object> parameters,
            CancellationToken cancellationToken = default) =>
            await _dbContext.Database.ExecuteSqlRawAsync(sql, parameters ?? Array.Empty<object>(), cancellationToken)
                .ConfigureAwait(false);

        /// <summary>
        /// Adds a new entity synchronously.
        /// </summary>
        /// <param name="entity">The entity to Add.</param>
        public virtual T Add(T entity)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }
            return _dbSet.Add(entity).Entity;
        }

        /// <summary>
        /// Adds a new entity asynchronously.
        /// </summary>
        /// <param name="entity">The entity to Add.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        public virtual async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }
            var entry = await _dbSet.AddAsync(entity, cancellationToken).ConfigureAwait(false);
            return entry.Entity;
        }

        /// <summary>
        /// Adds a range of entities synchronously.
        /// </summary>
        /// <param name="entities">The entities to Add.</param>
        public virtual void Add(params T[] entities) => _dbSet.AddRange(entities);

        /// <summary>
        /// Adds a range of entities synchronously.
        /// </summary>
        /// <param name="entities">The entities to Add.</param>
        public virtual void Add(IEnumerable<T> entities) => _dbSet.AddRange(entities);

        /// <summary>
        /// Adds a range of entities asynchronously.
        /// </summary>
        /// <param name="entities">The entities to Add.</param>
        /// <returns>A <see cref="Task" /> that represents the asynchronous Add operation.</returns>
        public virtual Task AddAsync(params T[] entities) => _dbSet.AddRangeAsync(entities);

        /// <summary>
        /// Adds a range of entities asynchronously.
        /// </summary>
        /// <param name="entities">The entities to Add.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
        /// <returns>A <see cref="Task"/> that represents the asynchronous Add operation.</returns>
        public virtual Task AddAsync(IEnumerable<T> entities, CancellationToken cancellationToken = default) =>
            _dbSet.AddRangeAsync(entities, cancellationToken);

        public virtual void Delete(T entity)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }
            _dbSet.Remove(entity);
        }

        public virtual void Delete(object id)
        {
            if (id == null)
            {
                throw new ArgumentNullException(nameof(id));
            }

            if (id is object[] compositeKeys)
            {
                var foundComposite = _dbSet.Find(compositeKeys);
                if (foundComposite != null)
                {
                    _dbSet.Remove(foundComposite);
                }
                return;
            }

            var entityType = _dbContext.Model.FindEntityType(typeof(T));
            var primaryKey = entityType?.FindPrimaryKey();

            if (primaryKey == null || primaryKey.Properties.Count != 1)
            {
                var foundFallback = _dbSet.Find(id);
                if (foundFallback != null)
                {
                    _dbSet.Remove(foundFallback);
                }
                return;
            }

            var keyProperty = primaryKey.Properties[0];
            var keyName = keyProperty.Name;
            var targetKeyType = Nullable.GetUnderlyingType(keyProperty.ClrType) ?? keyProperty.ClrType;
            var normalizedId = targetKeyType.IsInstanceOfType(id)
                ? id
                : Convert.ChangeType(id, targetKeyType);

            // 1. Reuse already-tracked entity to avoid EF Core key-tracking conflict
            var trackedEntry = _dbContext.ChangeTracker
                .Entries<T>()
                .FirstOrDefault(e =>
                    e.State != EntityState.Detached &&
                    Equals(e.Property(keyName).CurrentValue, normalizedId));

            if (trackedEntry != null)
            {
                _dbSet.Remove(trackedEntry.Entity);
                return;
            }

            // 2. Fast stub delete when T has a public parameterless constructor & writable key property
            var typeInfo = typeof(T).GetTypeInfo();
            var clrProp = typeInfo.GetProperty(
                keyName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var defaultCtor = typeof(T).GetConstructor(Type.EmptyTypes);

            if (defaultCtor != null && clrProp != null && clrProp.CanWrite)
            {
                var stub = Activator.CreateInstance<T>();
                clrProp.SetValue(stub, normalizedId);
                _dbContext.Entry(stub).State = EntityState.Deleted;
                return;
            }

            // 3. Fallback to Find + Remove (e.g. types without parameterless constructor)
            var existing = _dbSet.Find(normalizedId);
            if (existing != null)
            {
                _dbSet.Remove(existing);
            }
        }

        public virtual void Delete(params T[] entities)
        {
            _dbSet.RemoveRange(entities);
        }

        public virtual void Delete(IEnumerable<T> entities)
        {
            _dbSet.RemoveRange(entities);
        }

        public virtual T Update(T entity)
        {
            if (entity == null)
            {
                throw new ArgumentNullException(nameof(entity));
            }
            return _dbSet.Update(entity).Entity;
        }

        public virtual void Update(params T[] entities)
        {
            _dbSet.UpdateRange(entities);
        }

        public virtual void Update(IEnumerable<T> entities)
        {
            _dbSet.UpdateRange(entities);
        }
    }
}

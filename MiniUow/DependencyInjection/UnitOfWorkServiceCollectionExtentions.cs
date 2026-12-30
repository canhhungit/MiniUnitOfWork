//-----------------------------------------------------------------------
// <copyright>
// Copyright (c) CanhHungIT. All rights reserved.
// https://www.nuget.org/packages/MiniUow/
// </copyright>
//-----------------------------------------------------------------------

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MiniUow.DependencyInjection
{
    public static class UnitOfWorkServiceCollectionExtentions
    {
        private static void RegisterContextUnitOfWork<TContext>(IServiceCollection services)
            where TContext : DbContext
        {
            services.AddScoped<UnitOfWork<TContext>>(sp =>
                new UnitOfWork<TContext>(sp.GetRequiredService<TContext>(), ownsContext: false));
            services.AddScoped<IUnitOfWork<TContext>>(sp => sp.GetRequiredService<UnitOfWork<TContext>>());
        }

        public static IServiceCollection AddUnitOfWork<TContext>(this IServiceCollection services)
            where TContext : DbContext
        {
            RegisterContextUnitOfWork<TContext>(services);
            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork<TContext>>());
            services.AddScoped<IRepositoryFactory>(sp => sp.GetRequiredService<UnitOfWork<TContext>>());
            return services;
        }

        public static IServiceCollection AddUnitOfWork<TContext1, TContext2>(this IServiceCollection services)
            where TContext1 : DbContext
            where TContext2 : DbContext
        {
            RegisterContextUnitOfWork<TContext1>(services);
            RegisterContextUnitOfWork<TContext2>(services);
            services.TryAddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            services.TryAddScoped<IRepositoryFactory>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            return services;
        }

        public static IServiceCollection AddUnitOfWork<TContext1, TContext2, TContext3>(
            this IServiceCollection services)
            where TContext1 : DbContext
            where TContext2 : DbContext
            where TContext3 : DbContext
        {
            RegisterContextUnitOfWork<TContext1>(services);
            RegisterContextUnitOfWork<TContext2>(services);
            RegisterContextUnitOfWork<TContext3>(services);
            services.TryAddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            services.TryAddScoped<IRepositoryFactory>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            return services;
        }

        public static IServiceCollection AddUnitOfWork<TContext1, TContext2, TContext3, TContext4>(
            this IServiceCollection services)
            where TContext1 : DbContext
            where TContext2 : DbContext
            where TContext3 : DbContext
            where TContext4 : DbContext
        {
            RegisterContextUnitOfWork<TContext1>(services);
            RegisterContextUnitOfWork<TContext2>(services);
            RegisterContextUnitOfWork<TContext3>(services);
            RegisterContextUnitOfWork<TContext4>(services);
            services.TryAddScoped<IUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            services.TryAddScoped<IRepositoryFactory>(sp => sp.GetRequiredService<UnitOfWork<TContext1>>());
            return services;
        }
    }
}

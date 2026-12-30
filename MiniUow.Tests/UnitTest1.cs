using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniUow.DependencyInjection;
using MiniUow.Paging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MiniUow.Tests;

public class UnitOfWorkTests
{
    private static TestDbContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new TestDbContext(options);
    }

    private static (SqliteConnection Connection, TestDbContext Context) CreateSqliteContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(connection)
            .Options;
        var context = new TestDbContext(options);
        context.Database.EnsureCreated();
        return (connection, context);
    }

    [Fact]
    public void Constructor_NullContext_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new UnitOfWork<TestDbContext>(null!));
        Assert.Throws<ArgumentNullException>(() => new Repository<User>(null!));
    }

    [Fact]
    public async Task GetRepository_ReturnsSameInstance_And_ThrowsAfterDispose()
    {
        using var context = CreateInMemoryContext();
        var uow = new UnitOfWork<TestDbContext>(context);

        var repo1 = uow.GetRepository<User>();
        var repo2 = uow.GetRepository<User>();

        Assert.Same(repo1, repo2);

        uow.Dispose();
        uow.Dispose(); // idempotent

        Assert.Throws<ObjectDisposedException>(() => uow.GetRepository<User>());
        Assert.Throws<ObjectDisposedException>(() => uow.SaveChanges());
        await Assert.ThrowsAsync<ObjectDisposedException>(() => uow.SaveChangesAsync());
    }

    [Fact]
    public void ManualUnitOfWork_Dispose_DisposesOwnedDbContext()
    {
        var context = CreateInMemoryContext();
        var uow = new UnitOfWork<TestDbContext>(context);
        uow.Dispose();

        Assert.Throws<ObjectDisposedException>(() => context.Users.Count());
    }

    [Fact]
    public void AddUnitOfWork_DI_SharesSingleScopedInstance_And_DoesNotDisposeContextEarly()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(opt =>
            opt.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddUnitOfWork<TestDbContext>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var genericUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork<TestDbContext>>();
        var factory = scope.ServiceProvider.GetRequiredService<IRepositoryFactory>();
        var dbContext = scope.ServiceProvider.GetRequiredService<TestDbContext>();

        Assert.Same(uow, genericUow);
        Assert.Same(uow, factory);

        uow.GetRepository<User>().Add(new User { Name = "ScopedUser", Age = 22 });
        uow.SaveChanges();

        // Explicit Dispose on DI-managed UnitOfWork must NOT kill the DI-owned DbContext
        uow.Dispose();
        Assert.Equal(1, dbContext.Users.Count());
    }

    [Fact]
    public void AddUnitOfWork_MultipleContexts_RegistersAllAndDefaultUnitOfWork()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TestDbContext>(opt => opt.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddDbContext<SecondaryDbContext>(opt => opt.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddUnitOfWork<TestDbContext, SecondaryDbContext>();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var uow1 = scope.ServiceProvider.GetRequiredService<IUnitOfWork<TestDbContext>>();
        var uow2 = scope.ServiceProvider.GetRequiredService<IUnitOfWork<SecondaryDbContext>>();
        var defaultUow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        Assert.Same(uow1, defaultUow);
        Assert.NotNull(uow2);
    }

    [Fact]
    public async Task Crud_SyncAndAsync_WorksCorrectly()
    {
        using var context = CreateInMemoryContext();
        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        var u1 = repo.Add(new User { Name = "Alice", Age = 30, Salary = 100m });
        var u2 = await repo.AddAsync(new User { Name = "Bob", Age = 25, Salary = 200m }, CancellationToken.None);
        repo.Add(
            new User { Name = "Charlie", Age = 35, Salary = 300m },
            new User { Name = "Diana", Age = 40, Salary = 400m });
        await repo.AddAsync(new List<User> { new() { Name = "Eve", Age = 28, Salary = 500m } });

        var rows = await uow.SaveChangesAsync(CancellationToken.None);
        Assert.Equal(5, rows);

        u1.Name = "Alice Updated";
        repo.Update(u1);
        u2.Age = 26;
        repo.Update(new[] { u2 });
        await uow.SaveChangesAsync();

        Assert.Equal("Alice Updated", (await repo.FindAsync(u1.Id)).Name);
        Assert.Equal(26, repo.Find(u2.Id).Age);

        repo.Delete(u1);
        repo.Delete(new[] { u2 });
        await uow.SaveChangesAsync();

        Assert.Equal(3, await repo.CountAsync());
    }

    [Fact]
    public void DeleteById_WhenEntityAlreadyTracked_DoesNotThrowTrackingConflict()
    {
        using var context = CreateInMemoryContext();
        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        var user = new User { Name = "TrackedUser", Age = 20 };
        repo.Add(user);
        uow.SaveChanges();

        // Entity is currently tracked by DbContext; Delete(id) previously threw InvalidOperationException
        repo.Delete(user.Id);
        uow.SaveChanges();

        Assert.False(repo.Exists());
    }

    [Fact]
    public void DeleteById_WhenEntityUntracked_DeletesViaStub_OnSqlite()
    {
        var (connection, context) = CreateSqliteContext();
        using var _ = connection;
        using var __ = context;

        context.Users.Add(new User { Name = "Untracked", Age = 33 });
        context.SaveChanges();
        var userId = context.Users.Select(u => u.Id).Single();
        context.ChangeTracker.Clear();

        using var uow = new UnitOfWork<TestDbContext>(context, ownsContext: false);
        uow.GetRepository<User>().Delete(userId);
        uow.SaveChanges();

        Assert.Equal(0, context.Users.Count());
    }

    [Fact]
    public void DeleteById_CompositeKey_NoDefaultCtor_And_NullId()
    {
        using var context = CreateInMemoryContext();
        using var uow = new UnitOfWork<TestDbContext>(context);

        var tagRepo = uow.GetRepository<UserTag>();
        tagRepo.Add(new UserTag { UserId = 1, TagId = 2 });
        var immutableRepo = uow.GetRepository<ImmutableNote>();
        immutableRepo.Add(new ImmutableNote(10, "hello"));
        uow.SaveChanges();
        context.ChangeTracker.Clear();

        tagRepo.Delete(new object[] { 1, 2 });
        immutableRepo.Delete(10);
        uow.SaveChanges();

        Assert.Equal(0, tagRepo.Count());
        Assert.Equal(0, immutableRepo.Count());
        Assert.Throws<ArgumentNullException>(() => tagRepo.Delete((object)null!));
    }

    [Fact]
    public async Task ValueType_And_Dto_Projections_WorkAcrossMethods()
    {
        using var context = CreateInMemoryContext();
        context.Users.AddRange(
            new User { Name = "A", Age = 10, Salary = 100m },
            new User { Name = "B", Age = 20, Salary = 200m },
            new User { Name = "C", Age = 30, Salary = 300m }
        );
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        int maxAgeId = repo.FirstOrDefault(
            selector: u => u.Age,
            orderBy: q => q.OrderByDescending(u => u.Age));
        Assert.Equal(30, maxAgeId);

        int asyncAge = await repo.FirstOrDefaultAsync(
            selector: u => u.Age,
            predicate: u => u.Name == "B");
        Assert.Equal(20, asyncAge);

        var allAges = repo.GetAll(selector: u => u.Age, orderBy: q => q.OrderBy(u => u.Age)).ToList();
        Assert.Equal(new[] { 10, 20, 30 }, allAges);

        var pagedTuples = await repo.GetPagedListAsync(
            selector: u => new ValueTuple<string?, int>(u.Name, u.Age),
            orderBy: q => q.OrderBy(u => u.Age),
            pageIndex: 0,
            pageSize: 2);
        Assert.Equal(3, pagedTuples.Count);
        Assert.Equal(2, pagedTuples.Items.Count());
    }

    [Fact]
    public async Task DynamicLinq_ParameterizedPredicateArgs_WorksAcrossSyncAndAsync()
    {
        using var context = CreateInMemoryContext();
        context.Users.AddRange(
            new User { Name = "Alice", Age = 22 },
            new User { Name = "Alice", Age = 35 },
            new User { Name = "Bob", Age = 40 }
        );
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        var first = await repo.FirstOrDefaultAsync(
            predicate: "Name == @0 && Age >= @1",
            orderBy: "Age desc",
            predicateArgs: new object[] { "Alice", 20 });
        Assert.NotNull(first);
        Assert.Equal(35, first.Age);

        var paged = await repo.GetPagedListAsync(
            selector: u => u.Age,
            predicate: "Name == @0",
            orderBy: "Age asc",
            pageIndex: 0,
            pageSize: 10,
            predicateArgs: new object[] { "Alice" });
        Assert.Equal(new[] { 22, 35 }, paged.Items);

        var syncPaged = repo.GetPagedList(
            predicate: "Name == @0",
            orderBy: "Age desc",
            index: 0,
            size: 1,
            predicateArgs: new object[] { "Alice" });
        Assert.Single(syncPaged.Items);
        Assert.Equal(35, syncPaged.Items.First().Age);
    }

    [Fact]
    public async Task Aggregations_And_Include_And_IgnoreQueryFilters_Work()
    {
        var (connection, context) = CreateSqliteContext();
        using var _ = connection;
        using var __ = context;

        var activeGroup = new Group { Title = "Admins" };
        context.Groups.Add(activeGroup);
        context.Users.AddRange(
            new User { Name = "U1", Age = 20, Salary = 100m, IsDeleted = false, Group = activeGroup },
            new User { Name = "U2", Age = 40, Salary = 300m, IsDeleted = false, Group = activeGroup },
            new User { Name = "Deleted", Age = 50, Salary = 500m, IsDeleted = true, Group = activeGroup }
        );
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork<TestDbContext>(context, ownsContext: false);
        var repo = uow.GetRepository<User>();

        Assert.True(repo.Any());
        Assert.True(await repo.AnyAsync(u => u.Age == 40));
        Assert.True(await repo.ExistsAsync());
        Assert.Equal(2, repo.Count());
        Assert.Equal(2L, await repo.LongCountAsync());

        Assert.Equal(20, repo.Min(selector: u => u.Age));
        Assert.Equal(40, await repo.MaxAsync(selector: u => u.Age));

        using (var inMemory = CreateInMemoryContext())
        {
            inMemory.Users.AddRange(
                new User { Name = "M1", Salary = 100m },
                new User { Name = "M2", Salary = 300m }
            );
            await inMemory.SaveChangesAsync();
            using var memUow = new UnitOfWork<TestDbContext>(inMemory);
            var memRepo = memUow.GetRepository<User>();
            Assert.Equal(400m, memRepo.Sum(selector: u => u.Salary));
            Assert.Equal(200m, await memRepo.AverageAsync(selector: u => u.Salary));
        }

        var singleWithGroup = await repo.SingleAsync(
            predicate: u => u.Name == "U1",
            include: q => q.Include(u => u.Group));
        Assert.NotNull(singleWithGroup?.Group);
        Assert.Equal("Admins", singleWithGroup.Group!.Title);

        var allIncludingDeleted = await repo.CountAsync();
        Assert.Equal(2, allIncludingDeleted);

        var deletedUser = await repo.FirstOrDefaultAsync(
            predicate: u => u.Name == "Deleted",
            ignoreQueryFilters: true);
        Assert.NotNull(deletedUser);

        Assert.Throws<ArgumentNullException>(() => repo.Max<int>(selector: null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => repo.SumAsync(selector: null!));
    }

    [Fact]
    public void Paginate_Sync_MaterializesItems_SafeAfterContextDisposed()
    {
        IPaginate<User> page;
        using (var context = CreateInMemoryContext())
        {
            context.Users.AddRange(
                new User { Name = "U1" },
                new User { Name = "U2" },
                new User { Name = "U3" }
            );
            context.SaveChanges();

            using var uow = new UnitOfWork<TestDbContext>(context);
            page = uow.GetRepository<User>().GetPagedList(predicate: _ => true, index: 0, size: 2);
        }

        // Context is already disposed; materialized Items must enumerate cleanly
        Assert.Equal(3, page.Count);
        Assert.Equal(2, page.Pages);
        Assert.False(page.HasPrevious);
        Assert.True(page.HasNext);
        Assert.Equal(2, page.Items.Count());
    }

    [Fact]
    public async Task Paginate_InvalidArguments_And_Empty_And_Converter()
    {
        using var context = CreateInMemoryContext();
        context.Users.AddRange(new User { Name = "U1" }, new User { Name = "U2" }, new User { Name = "U3" });
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        Assert.Throws<ArgumentOutOfRangeException>(() => repo.GetPagedList(predicate: _ => true, index: -1, size: 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => repo.GetPagedList(predicate: _ => true, index: 0, size: 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repo.GetPagedListAsync(predicate: _ => true, index: 0, size: 0));
        await Assert.ThrowsAsync<ArgumentException>(() => context.Users.ToPaginateAsync(index: 0, size: 2, from: 1));

        var empty = Paginate.Empty<User>();
        Assert.Empty(empty.Items);

        var page = await repo.GetPagedListAsync(predicate: _ => true, index: 1, size: 2);
        var mapped = Paginate.From(page, items => items.Select(u => u.Name ?? string.Empty));
        Assert.Single(mapped.Items);
        Assert.True(mapped.HasPrevious);
        Assert.False(mapped.HasNext);
    }

    [Fact]
    public async Task Relational_Query_And_ExecuteSqlCommand_WorkOnSqlite()
    {
        var (connection, context) = CreateSqliteContext();
        using var _ = connection;
        using var __ = context;

        using var uow = new UnitOfWork<TestDbContext>(context, ownsContext: false);
        var repo = uow.GetRepository<User>();

        repo.Add(new User { Name = "SqlUser", Age = 25, Salary = 10m, IsDeleted = false });
        await uow.SaveChangesAsync();

        var updated = await repo.ExecuteSqlCommandAsync(
            "UPDATE Users SET Age = {0} WHERE Name = {1}",
            new object[] { 99, "SqlUser" });
        Assert.Equal(1, updated);

        var queried = repo.Query("SELECT * FROM Users WHERE Name = {0}", "SqlUser").AsNoTracking().ToList();
        Assert.Single(queried);
        Assert.Equal(99, queried[0].Age);

        var syncUpdated = repo.ExecuteSqlCommand(
            "UPDATE Users SET Age = {0} WHERE Name = {1}",
            100, "SqlUser");
        Assert.Equal(1, syncUpdated);
    }

    [Fact]
    public async Task AllRemainingReadOverloads_WithAndWithoutPredicate_Work()
    {
        using var context = CreateInMemoryContext();
        context.Users.AddRange(
            new User { Name = "A", Age = 10, Salary = 100m },
            new User { Name = "B", Age = 20, Salary = 200m },
            new User { Name = "C", Age = 30, Salary = 300m }
        );
        await context.SaveChangesAsync();

        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        // Predicate variants of Count, LongCount, Min, Max, Sum, Average (sync & async)
        Assert.Equal(2, repo.Count(u => u.Age >= 20));
        Assert.Equal(2L, repo.LongCount(u => u.Age >= 20));
        Assert.Equal(2L, await repo.LongCountAsync(u => u.Age >= 20));
        Assert.Equal(20, repo.Min(u => u.Age >= 20, u => u.Age));
        Assert.Equal(20, await repo.MinAsync(u => u.Age >= 20, u => u.Age));
        Assert.Equal(30, repo.Max(u => u.Age >= 20, u => u.Age));
        Assert.Equal(30, await repo.MaxAsync(u => u.Age >= 20, u => u.Age));
        Assert.Equal(500m, repo.Sum(u => u.Age >= 20, u => u.Salary));
        Assert.Equal(500m, await repo.SumAsync(u => u.Age >= 20, u => u.Salary));
        Assert.Equal(250m, repo.Average(u => u.Age >= 20, u => u.Salary));
        Assert.Equal(250m, await repo.AverageAsync(u => u.Age >= 20, u => u.Salary));

        // Single sync
        var single = repo.Single(u => u.Name == "B");
        Assert.Equal(20, single.Age);

        // FirstOrDefault dynamic string + selector overloads
        Assert.Equal("B", repo.FirstOrDefault(predicate: "Age == @0", predicateArgs: new object[] { 20 }).Name);
        Assert.Equal(20, repo.FirstOrDefault(u => u.Age, predicate: "Name == @0", predicateArgs: new object[] { "B" }));
        Assert.Equal(20, await repo.FirstOrDefaultAsync(u => u.Age, predicate: "Name == @0", predicateArgs: new object[] { "B" }));

        // GetAll & GetAllAsync overloads
        Assert.Equal(2, repo.GetAll(predicate: "Age >= @0", predicateArgs: new object[] { 20 }).Count());
        Assert.Equal(2, repo.GetAll(u => u.Age, predicate: "Age >= @0", predicateArgs: new object[] { 20 }).Count());
        Assert.Equal(3, (await repo.GetAllAsync(predicate: _ => true)).Count());
        Assert.Equal(2, (await repo.GetAllAsync(predicate: "Age >= @0", predicateArgs: new object[] { 20 })).Count());
        Assert.Equal(2, (await repo.GetAllAsync(u => u.Age, predicate: u => u.Age >= 20)).Count());
        Assert.Equal(2, (await repo.GetAllAsync(u => u.Age, predicate: "Age >= @0", predicateArgs: new object[] { 20 })).Count());

        // GetPagedList selector sync overloads
        var p1 = repo.GetPagedList(u => u.Age, predicate: u => u.Age >= 20, index: 0, size: 10);
        Assert.Equal(2, p1.Count);
        var p2 = repo.GetPagedList(u => u.Age, predicate: "Age >= @0", orderBy: "Age asc", index: 0, size: 10, predicateArgs: new object[] { 20 });
        Assert.Equal(new[] { 20, 30 }, p2.Items);
    }

    [Fact]
    public async Task Repository_DeleteRange_And_AddUnitOfWork_3And4Contexts_Work()
    {
        using var context = CreateInMemoryContext();
        using var uow = new UnitOfWork<TestDbContext>(context);
        var repo = uow.GetRepository<User>();

        var users = new List<User>
        {
            new() { Name = "D1" },
            new() { Name = "D2" }
        };
        repo.Add(users);
        await uow.SaveChangesAsync();

        repo.Update(users);
        await uow.SaveChangesAsync();

        repo.Delete((IEnumerable<User>)users);
        await uow.SaveChangesAsync();
        Assert.Equal(0, repo.Count());

        // Test 3-context and 4-context DI extensions
        var services3 = new ServiceCollection();
        services3.AddDbContext<TestDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services3.AddDbContext<SecondaryDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services3.AddDbContext<ThirdDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services3.AddUnitOfWork<TestDbContext, SecondaryDbContext, ThirdDbContext>();
        using var p3 = services3.BuildServiceProvider();
        using var s3 = p3.CreateScope();
        Assert.NotNull(s3.ServiceProvider.GetRequiredService<IUnitOfWork<ThirdDbContext>>());

        var services4 = new ServiceCollection();
        services4.AddDbContext<TestDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services4.AddDbContext<SecondaryDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services4.AddDbContext<ThirdDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services4.AddDbContext<FourthDbContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services4.AddUnitOfWork<TestDbContext, SecondaryDbContext, ThirdDbContext, FourthDbContext>();
        using var p4 = services4.BuildServiceProvider();
        using var s4 = p4.CreateScope();
        Assert.NotNull(s4.ServiceProvider.GetRequiredService<IUnitOfWork<FourthDbContext>>());
    }

    [Fact]
    public void Paginate_Enumerable_And_Converter_Work()
    {
        IEnumerable<int> source = new[] { 1, 2, 3, 4, 5 };
        var paged = source.ToPaginate(index: 1, size: 2);
        Assert.Equal(new[] { 3, 4 }, paged.Items);
        Assert.Equal(3, paged.Pages);

        var converted = source.ToPaginate(items => items.Select(x => x * 10), index: 0, size: 2);
        Assert.Equal(new[] { 10, 20 }, converted.Items);
    }
}

public class ThirdDbContext : DbContext
{
    public ThirdDbContext(DbContextOptions<ThirdDbContext> options) : base(options) { }
}

public class FourthDbContext : DbContext
{
    public FourthDbContext(DbContextOptions<FourthDbContext> options) : base(options) { }
}

public class TestDbContext : DbContext
{
    public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<UserTag> UserTags => Set<UserTag>();
    public DbSet<ImmutableNote> ImmutableNotes => Set<ImmutableNote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasQueryFilter(u => !u.IsDeleted);
        modelBuilder.Entity<UserTag>().HasKey(ut => new { ut.UserId, ut.TagId });
        modelBuilder.Entity<ImmutableNote>(b =>
        {
            b.HasKey(n => n.Id);
            b.Property(n => n.Id).ValueGeneratedNever();
            b.Property(n => n.Text);
        });
    }
}

public class SecondaryDbContext : DbContext
{
    public SecondaryDbContext(DbContextOptions<SecondaryDbContext> options) : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();
}

public class Group
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
}

public class User
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public int Age { get; set; }
    public decimal Salary { get; set; }
    public bool IsDeleted { get; set; }
    public int? GroupId { get; set; }
    public Group? Group { get; set; }
}

public class UserTag
{
    public int UserId { get; set; }
    public int TagId { get; set; }
}

public class ImmutableNote
{
    public ImmutableNote(int id, string text)
    {
        Id = id;
        Text = text;
    }

    public int Id { get; }
    public string Text { get; }
}

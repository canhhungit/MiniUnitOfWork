# Generic Repository Pattern and Unit Of Work for Entity Framework Core

[![Build, Test & Publish MiniUow](https://github.com/canhhungit/MiniUnitOfWork/actions/workflows/publish.yml/badge.svg)](https://github.com/canhhungit/MiniUnitOfWork/actions/workflows/publish.yml)
[![NuGet Version](https://img.shields.io/nuget/v/MiniUow.svg)](https://www.nuget.org/packages/MiniUow/)

A lightweight, clean **Generic Repository Pattern** and **Unit of Work** abstraction layer for Entity Framework Core.

## Supported Target Frameworks

- `.NET 8.0+` (`net8.0` → Entity Framework Core `8.0.x`)
- `.NET Standard 2.0` (`netstandard2.0` → Entity Framework Core `3.1.x` / .NET Framework 4.6.1+)

## Installation

### NuGet.org

```bash
dotnet add package MiniUow
```

### GitHub Packages

Add the GitHub Packages source (once), then install:

```bash
dotnet nuget add source "https://nuget.pkg.github.com/canhhungit/index.json" --name github-canhhungit
dotnet add package MiniUow
```

## Documentation

### `Program.cs` / `Startup.cs`

```csharp
using MiniUow.DependencyInjection;

services
    .AddDbContext<SampleContext>(options =>
        options.UseSqlServer(Configuration.GetConnectionString("SampleDatabase")))
    .AddUnitOfWork<SampleContext>();
```

### Controller / Service Usage

```csharp
private readonly IUnitOfWork _uow;

public UserService(IUnitOfWork unitOfWork)
{
    _uow = unitOfWork;
}

public async Task QueryExamplesAsync(string value, CancellationToken ct)
{
    var repo = _uow.GetRepository<TblUser>();

    // Exists check with CancellationToken
    bool isExists = await repo.ExistsAsync(p => p.Username == value, ct);

    // Strongly-typed paged query
    var page = await repo.GetPagedListAsync(
        predicate: p => p.Username.Contains(value) || p.Email.Contains(value),
        orderBy: q => q.OrderBy(p => p.Username),
        include: q => q.Include(x => x.TblUserGroup),
        index: 0,
        size: 20,
        cancellationToken: ct);

    // Parameterized Dynamic LINQ (safe against query injection)
    var dynamicPage = await repo.GetPagedListAsync(
        predicate: "Username == @0 && IsActive == @1",
        orderBy: "Username desc",
        include: q => q.Include(x => x.TblUserGroup),
        index: 0,
        size: 20,
        cancellationToken: ct,
        predicateArgs: new object[] { value, true });

    // Project directly to value types or DTOs
    var ids = repo.GetAll(selector: u => u.Id).ToList();
    var summaries = await repo.GetPagedListAsync(
        selector: u => new { u.Username, u.Name },
        cancellationToken: ct);
}

public async Task<TblUser> CreateAsync(CancellationToken ct)
{
    var user = new TblUser
    {
        Username = "MiniUow",
        CreateDate = DateTime.UtcNow
    };

    var created = await _uow.GetRepository<TblUser>().AddAsync(user, ct);
    await _uow.SaveChangesAsync(ct);
    return created;
}

public void Update(string value)
{
    // Pass disableTracking: false when loading an entity for update
    var user = _uow.GetRepository<TblUser>().FirstOrDefault(
        p => p.Username == value,
        disableTracking: false);

    if (user != null)
    {
        user.UpdateDate = DateTime.UtcNow;
        _uow.GetRepository<TblUser>().Update(user);
        _uow.SaveChanges();
    }
}

public void DeleteById(int id)
{
    _uow.GetRepository<TblUser>().Delete(id);
    _uow.SaveChanges();
}
```

## License

MIT © [CanhHungIT](https://github.com/canhhungit/MiniUnitOfWork)

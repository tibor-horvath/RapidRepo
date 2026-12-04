using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RapidRepo.Sample.Data;
using RapidRepo.Sample.Endpoints;
using RapidRepo.Sample.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// The named in-memory database is shared by each context's connection. Keep a separate connection open for
// the application lifetime so it survives between requests and starts fresh on every run.
var connectionString = "Data Source=RapidRepoSample;Mode=Memory;Cache=Shared";
builder.Services.AddSingleton<SqliteConnection>(_ =>
{
    var keepAliveConnection = new SqliteConnection(connectionString);
    keepAliveConnection.Open();
    return keepAliveConnection;
});
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite(connectionString));

builder.Services.AddHttpContextAccessor();
builder.Services.AddRapidRepo(options =>
{
    // The EF Core provider, over this DbContext.
    options.UseEntityFrameworkCore<ShopDbContext>();

    // Registers custom repositories, such as ProductRepository, against their interfaces.
    options.ScanAssembliesContaining<ProductRepository>();

    // The generated unit of work, injected as IShopUnitOfWork (scoped, like the DbContext).
    options.UseUnitOfWork<IShopUnitOfWork, ShopUnitOfWork>();

    // Commits stamp the request's user without being given one...
    options.UseCurrentUserProvider<HeaderUserProvider, Guid>();
    // ...and throw instead of stamping Guid.Empty when there is none.
    options.RequireCurrentUser = true;
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RapidRepoExceptionHandler>();

var app = builder.Build();
_ = app.Services.GetRequiredService<SqliteConnection>();

app.UseExceptionHandler();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ShopDbContext>().Database.EnsureCreatedAsync();
    await SeedData.SeedAsync(scope.ServiceProvider.GetRequiredService<IShopUnitOfWork>());
}

app.MapGet("/", () => Results.Redirect("/products"));
app.MapProductEndpoints();
app.MapOrderEndpoints();

app.Run();

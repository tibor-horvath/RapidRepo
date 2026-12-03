using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RapidRepo.Sample.Data;
using RapidRepo.Sample.Endpoints;
using RapidRepo.Sample.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// An in-memory SQLite database that lives as long as this connection, so the sample needs no setup and starts
// fresh on every run. A real application registers its database the usual way, for example
// options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()).
var connection = new SqliteConnection("DataSource=:memory:");
connection.Open();
builder.Services.AddSingleton(connection);
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlite(connection));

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

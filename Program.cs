using Gridly.Configuration;
using Gridly.Data;
using Gridly.EndPoints;
using Microsoft.EntityFrameworkCore;

var appDirectory = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
Directory.SetCurrentDirectory(appDirectory);

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = appDirectory
});

await builder.Services.AddTokenBucketRateLimiter();
builder.Services.Add(builder.Environment);
builder.Services.AddScoped();
builder.Services.AddSingleton();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<GridlyDbContext>().Database.MigrateAsync();
}

app.MapApiEndpoints();
app.UseStaticFiles();

app.UseTokenBucketRateLimiter();
app.MapFallbackToFile("index.html");

app.Run();

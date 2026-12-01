using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Gridly.Data;

// Used only by the dotnet-ef tooling, so migrations can be created without starting the app.
public class GridlyDbContextDesignTimeFactory : IDesignTimeDbContextFactory<GridlyDbContext>
{
    public GridlyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<GridlyDbContext>()
            .UseSqlite("Data Source=Gridly.design.db")
            .Options;
        return new GridlyDbContext(options);
    }
}

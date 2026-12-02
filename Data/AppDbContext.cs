using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }
}

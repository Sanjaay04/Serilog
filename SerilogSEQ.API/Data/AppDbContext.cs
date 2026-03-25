using Microsoft.EntityFrameworkCore;
using SerilogSEQ.API.Model;

namespace SerilogSEQ.API.Data
{
    public class AppDbContext:DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
    }
}

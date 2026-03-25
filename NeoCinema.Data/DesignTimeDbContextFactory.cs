using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace NeoCinema.Data
{
    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<NeoCinemaDBContext>
    {
        public NeoCinemaDBContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<NeoCinemaDBContext>();
            
            // Sử dụng connection string mặc định cho design time
            optionsBuilder.UseSqlServer("Data Source=DESKTOP-RPEV3A4;Initial Catalog=NeoCinema;Integrated Security=True;Encrypt=True;Trust Server Certificate=True");
            
            return new NeoCinemaDBContext(optionsBuilder.Options);
        }
    }
}

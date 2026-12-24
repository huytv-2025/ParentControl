using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Models;

namespace ParentControl.Web.Data
{
    public class ParentControlDbContext : DbContext
    {
        public ParentControlDbContext(
            DbContextOptions<ParentControlDbContext> options)
            : base(options)
        {
        }
                public DbSet<DocumentScan> DocumentScans { get; set; }
                public DbSet<AssetLiquidationScan> AssetLiquidationScans
                {
                    get;
                    set;
                }
        public DbSet<InventoryStocktake> InventoryStocktakes
        {
            get;
            set;
        }
    }

}
using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Models;

namespace ParentControl.Web.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<NotificationDevice> NotificationDevices
    {
        get;
        set;
    }
}
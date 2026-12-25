using Microsoft.EntityFrameworkCore;
using ParentControl.Web.Models;

namespace ParentControl.Web.Data;

public class NotificationDbContext : DbContext
{
    public NotificationDbContext(
        DbContextOptions<NotificationDbContext> options)
        : base(options)
    {
    }

    public DbSet<NotificationDevice> NotificationDevices { get; set; }
}

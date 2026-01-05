using Assignment.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Assignment.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser,ApplicationRole,string>
    {
        public DbSet<NDCApplication> NDCApplications { get; set; }
        public DbSet<NDCDocument> NDCDocuments { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Dealer> Dealers { get; set; }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<ApplicationUser>(entity =>
            {
                entity.HasIndex(e => e.CNIC)
                      .IsUnique()
                      .HasFilter("[CNIC] IS NOT NULL");

                entity.HasOne(u => u.Branch)
                      .WithMany(b => b.Users)
                      .HasForeignKey(u => u.BranchId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(u => u.Dealer)
                      .WithMany(d => d.Employees)
                      .HasForeignKey(u => u.DealerId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<Dealer>(entity =>
            {
                entity.HasOne(d => d.AdminUser)
                      .WithMany()
                      .HasForeignKey(d => d.AdminUserId)
                      .OnDelete(DeleteBehavior.NoAction);
            });
        }
    }
}

using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;
using TreeApi.Entities;

namespace TreeApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Tree> Trees => Set<Tree>();
    public DbSet<Node> Nodes => Set<Node>();
    public DbSet<Journal> Journals => Set<Journal>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(200).IsRequired();
        });

        b.Entity<Tree>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
        });

        b.Entity<Node>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.HasOne(x => x.Tree)
                .WithMany(x => x.Nodes)
                .HasForeignKey(x => x.TreeId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Parent)
                .WithMany(x => x.Children)
                .HasForeignKey(x => x.ParentId)
                .OnDelete(DeleteBehavior.Cascade);
            
            e.HasIndex(x => new { x.TreeId, x.ParentId, x.Name }).IsUnique();
        });

        b.Entity<Journal>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.EventId).IsRequired();
            e.Property(x => x.CreatedAt).IsRequired();
            e.Property(x => x.Text).HasColumnType("text").IsRequired();
            e.Property(x => x.Method).HasMaxLength(20);
            e.Property(x => x.Path).HasMaxLength(512);
        });
    }
}
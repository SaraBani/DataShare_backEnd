using DataShare.Domain.Files;
using DataShare.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace DataShare.Infrastructure.Database;

public sealed class DataShareDbContext(DbContextOptions<DataShareDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<SharedFile> Files => Set<SharedFile>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(user =>
        {
            user.ToTable("users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Id).HasColumnName("id").ValueGeneratedNever();
            user.Property(u => u.Email).HasColumnName("email");
            user.Property(u => u.PasswordHash).HasColumnName("password_hash");
            user.Property(u => u.CreatedAt).HasColumnName("created_at");
        });

        model.Entity<SharedFile>(file =>
        {
            file.ToTable("files");
            file.HasKey(f => f.Id);
            file.Property(f => f.Id).HasColumnName("id").ValueGeneratedNever();
            file.Property(f => f.OwnerId).HasColumnName("user_id");
            file.Property(f => f.LinkToken).HasColumnName("token");
            file.Property(f => f.Name).HasColumnName("original_name");
            file.Property(f => f.MimeType).HasColumnName("mime_type");
            file.Property(f => f.Size).HasColumnName("size_bytes");
            file.Property(f => f.StorageKey).HasColumnName("storage_key");
            file.Property(f => f.PasswordHash).HasColumnName("password_hash");
            file.Property(f => f.CreatedAt).HasColumnName("created_at");
            file.Property(f => f.ExpiresAt).HasColumnName("expires_at");
            file.Ignore(f => f.IsPasswordProtected);

            file.OwnsMany(f => f.Tags, tag =>
            {
                tag.ToTable("file_tags");
                tag.Property<Guid>("FileId").HasColumnName("file_id");
                tag.Property(t => t.Label).HasColumnName("label");
                tag.WithOwner().HasForeignKey("FileId");
                tag.HasKey("FileId", nameof(FileTag.Label));
            });
            file.Navigation(f => f.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}

using Microsoft.EntityFrameworkCore;

namespace Vchats_BE.Models
{
    public class WebDbContext : DbContext
    {
        public WebDbContext(DbContextOptions<WebDbContext> options) : base(options) { }

        public DbSet<User> Users { get; set; }
        public DbSet<Roles> Roles { get; set; }
        public DbSet<Permissions> Permissions { get; set; }
        public DbSet<Rolepermission> Rolepermissions { get; set; }
        public DbSet<FriendShip> FriendRequests { get; set; }
        public DbSet<Relationship> Relationships { get; set; }
        public DbSet<Message> Messages { get; set; }
        public DbSet<Conversation> Conversations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<User>()
                .HasIndex(u => u.CognitoSub)
                .IsUnique();

            modelBuilder.Entity<Roles>()
                .HasKey(r => r.RoleId);

            modelBuilder.Entity<Rolepermission>()
                .HasKey(rp => rp.Id);

            modelBuilder.Entity<Rolepermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Rolepermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);


            modelBuilder.Entity<FriendShip>(entity =>
            {
                entity.HasOne(f => f.Sender)
                    .WithMany(u => u.FriendshipsInitiated)    
                    .HasForeignKey(f => f.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(f => f.Receiver)
                    .WithMany()                              
                    .HasForeignKey(f => f.ReceiverId)
                    .OnDelete(DeleteBehavior.Restrict);
            });


            modelBuilder.Entity<FriendShip>()
                .HasIndex(fr => fr.Status);

            modelBuilder.Entity<FriendShip>()
                .HasIndex(fr => new { fr.SenderId, fr.ReceiverId, fr.Status });

            modelBuilder.Entity<Relationship>()
                .HasIndex(r => r.UserId);

            modelBuilder.Entity<Relationship>()
                .HasIndex(r => r.FriendId);

            modelBuilder.Entity<Relationship>()
                .HasIndex(r => new { r.UserId, r.FriendId })
                .IsUnique();

            modelBuilder.Entity<Conversation>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.HasOne(c => c.User1)
                    .WithMany(u => u.ConversationsAsUser1)
                    .HasForeignKey(c => c.User1Id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.User2)
                    .WithMany(u => u.ConversationsAsUser2)
                    .HasForeignKey(c => c.User2Id)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.User1Id, c.User2Id }).IsUnique();
            });


            modelBuilder.Entity<Message>(entity =>
            {
                entity.HasKey(m => m.Id);

                entity.HasOne(m => m.Conversation)
                    .WithMany(c => c.Messages)
                    .HasForeignKey(m => m.ConversationId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(m => m.Sender)
                    .WithMany()
                    .HasForeignKey(m => m.SenderId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(m => m.ConversationId);
                entity.HasIndex(m => new { m.ConversationId, m.SentAt });
                entity.HasIndex(m => m.SenderId);
            });
        }
    }
}

using Microsoft.EntityFrameworkCore;
using g.models;

namespace g.context
{
    public class PostContext : DbContext
    {
        public PostContext(DbContextOptions<PostContext> options)
            : base(options)
        {
        }

        public DbSet<ChatRooms> ChatRooms { get; set; }
        public DbSet<ChatMessages> ChatMessages { get; set; }
        public DbSet<User> Users { get; set; }

        public DbSet<UsersHasChatRooms> UsersHasChatRooms { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<UsersHasChatRooms>(entity =>
    {
        entity.HasKey(x => new { x.Users_idUsers, x.ChatRooms_Id });

        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.Users_idUsers);

        entity.HasOne<ChatRooms>()
            .WithMany()
            .HasForeignKey(x => x.ChatRooms_Id);
    });
}
}
}
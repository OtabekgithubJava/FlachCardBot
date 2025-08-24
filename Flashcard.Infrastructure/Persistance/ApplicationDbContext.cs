using Flashcard.Domain;
using Microsoft.EntityFrameworkCore;

namespace Flashcard.Infrastructure.Persistance;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
        // Database.Migrate();
    }
    
    
    public DbSet<User> Users { get; set; }
    public DbSet<Domain.Flashcard> Flashcards { get; set; }
    public DbSet<Vocabulary> Vocabularies { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Domain.Flashcard>()
            .HasOne(f => f.User)
            .WithMany(u => u.Flashcards)
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        
        modelBuilder.Entity<Vocabulary>()
            .HasOne(v => v.Flashcard)
            .WithMany(f => f.Vocabularies)
            .HasForeignKey(v => v.FlashcardId)
            .OnDelete(DeleteBehavior.Restrict);
        
        modelBuilder.Entity<Domain.Flashcard>()
            .Property(f => f.CreatedAt)
            .HasConversion(
                v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
    }
}
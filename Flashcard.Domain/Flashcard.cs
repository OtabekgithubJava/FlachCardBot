namespace Flashcard.Domain;

public class Flashcard
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public long UserId { get; set; }
    public User User { get; set; }
    public List<Vocabulary> Vocabularies { get; set; } = new List<Vocabulary>();
}
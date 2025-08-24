namespace Flashcard.Domain;

public class Vocabulary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EnglishWord { get; set; }
    public string Translation { get; set; }
    public Guid FlashcardId { get; set; }
    public Flashcard Flashcard { get; set; }
}
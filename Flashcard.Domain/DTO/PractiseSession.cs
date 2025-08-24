namespace Flashcard.Domain.DTO;

public class PractiseSession
{
    public Guid FlashcardId { get; set; }
    public List<Vocabulary> Vocabularies { get; set; }
    public int index { get; set; }
    public int ball { get; set; }
}
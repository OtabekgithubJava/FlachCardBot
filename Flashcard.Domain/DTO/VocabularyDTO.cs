namespace Flashcard.Domain.DTO;

public class VocabularyDTO
{
    public string EnglishWord { get; set; }
    public string Translation { get; set; }
    public Guid FlashcardId { get; set; }
}
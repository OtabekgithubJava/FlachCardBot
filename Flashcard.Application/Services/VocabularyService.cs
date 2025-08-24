using Flashcard.Application.Abstractions;
using Flashcard.Domain;
using Flashcard.Domain.DTO;
using Flashcard.Infrastructure.Persistance;

namespace Flashcard.Application.Services;

public class VocabularyService : IVocabService
{
    private readonly ApplicationDbContext _db;

    public VocabularyService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> Create(VocabularyDTO model)
    {
        var newVocab = new Vocabulary
        {
            EnglishWord = model.EnglishWord,
            Translation = model.Translation,
            FlashcardId = model.FlashcardId
        };

        await _db.Vocabularies.AddAsync(newVocab);
        await _db.SaveChangesAsync();

        return "Lug'at to'plamga qo'shildi!";
    }
}
using Flashcard.Domain.DTO;

namespace Flashcard.Application.Abstractions;

public interface IVocabService
{
    public Task<string> Create(VocabularyDTO model);
}
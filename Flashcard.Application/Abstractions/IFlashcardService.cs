using Flashcard.Domain.DTO;

namespace Flashcard.Application.Abstractions;

public interface IFlashcardService
{
    public Task<string> Create(FlashcardDTO model);
    public Task<List<Domain.Flashcard>> GetAll(long id);
    public Task<Domain.Flashcard> Get(string? id);
}
using Flashcard.Application.Abstractions;
using Flashcard.Domain.DTO;
using Flashcard.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;

namespace Flashcard.Application.Services;

public class FlashcardService : IFlashcardService
{
    private readonly ApplicationDbContext _db;

    public FlashcardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> Create(FlashcardDTO model)
    {
        var newCard = new Domain.Flashcard
        {
            Name = model.Name,
            UserId = model.UserId
        };

        await _db.Flashcards.AddAsync(newCard);
        await _db.SaveChangesAsync();

        return "Yangi karta yaratildi!";
    }

    public async Task<List<Domain.Flashcard>> GetAll(long id)
    {
        return await _db.Flashcards
            .Where(f => f.UserId == id)
            .Include(f => f.Vocabularies)
            .ToListAsync();
    }
    
    public async Task<Domain.Flashcard> Get(string id)
    {
        if (!Guid.TryParse(id, out Guid guid))
        {
            return null; 
        }
    
        var card = await _db.Flashcards
            .Include(f => f.Vocabularies)
            .FirstOrDefaultAsync(f => f.Id == guid);
        return card;
    }
}
using Flashcard.Application.Abstractions;
using Flashcard.Domain;
using Flashcard.Domain.DTO;
using Flashcard.Infrastructure.Persistance;
using Microsoft.EntityFrameworkCore;

namespace Flashcard.Application.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _db;

    public UserService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<string> Create(UserDTO model)
    {
        var user = await _db.Users.FindAsync(model.Id);

        if (user != null || !string.IsNullOrWhiteSpace(user?.Phone))
        {
            return "Siz ro'yhatdan allaqachon o'tgansiz";
        }
        
        var newUser = new User
        {
            Id = model.Id,
            Fullname = model.Fullname,
            Username = model.Username,
            Phone = model.Phone,
            Password = model.Password
        };

        await _db.Users.AddAsync(newUser);
        await _db.SaveChangesAsync();

        return "Siz muvaffaqqiyatli ro'yhatdan o'tdingiz! Endi flashcard yaratishingiz mumkin";
    }

    public async Task<string> Login(long id, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            return "Parolingiz yaroqsiz!";
        }

        var user = await _db.Users.FindAsync(id);

        if (user == null)
        {
            return "Siz ro'yhatdan o'tishingiz kerak!";
        }

        if (!user.Password.Equals(password))
        {
            return "Siz kiritgan parol xato!";
        }

        return "ok";
    }

    public async Task<User> Get(long id)
    {
        var user = await _db.Users
            .Include(u => u.Flashcards)
            .FirstOrDefaultAsync(u => u.Id == id);

        return user;
    }
}
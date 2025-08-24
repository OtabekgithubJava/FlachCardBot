using Flashcard.Domain;
using Flashcard.Domain.DTO;

namespace Flashcard.Application.Abstractions;

public interface IUserService
{
    public Task<string> Create(UserDTO model);
    public Task<string> Login(long id, string password);
    public Task<User> Get(long id);
}
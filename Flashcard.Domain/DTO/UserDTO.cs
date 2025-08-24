namespace Flashcard.Domain.DTO;

public class UserDTO
{
    public long Id { get; set; }
    public string? Fullname { get; set; }
    public string? Phone { get; set; }
    public string? Username { get; set; }
    public string Password { get; set; }
}
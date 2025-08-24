namespace Flashcard.Domain;

public class User
{
    public long Id { get; set; }
    public string? Fullname { get; set; }
    public string? Phone { get; set; }
    public string? Username { get; set; }
    public string Password { get; set; }
    public List<Flashcard> Flashcards = new List<Flashcard>();
}
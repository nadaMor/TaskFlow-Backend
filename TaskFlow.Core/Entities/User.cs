namespace TaskFlow.Core.Entities;

public class User
{
    public Guid Id { get; set; } //Guid est un id unique (auto) sous forme 8f14e45f-ea2b-41d4-a716-446655440000

    public string FirstName {get; set; } = string.Empty; // initialise les chaines avec val vide plutot que null

    public string LastName {get; set; } = string.Empty;

    public string Email {get; set; } = string.Empty;

    public string PasswordHash {get; set; } = string.Empty; // hash securise et pas le mdp original

    public DateTime CreatedAt {get; set; } = DateTime.UtcNow;
}
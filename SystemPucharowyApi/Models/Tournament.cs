namespace SystemPucharowyApi.Models;

public class Tournament
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string Status { get; set; } = "Created"; // Created, Started, Finished

    public int? BracketId { get; set; }
    public Bracket? Bracket { get; set; }

    public ICollection<User> Participants { get; set; } = new List<User>();
}
namespace MovieRental.Models;

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsAvailable { get; set; } = true;
    public int GenreId { get; set; }
    public Genre? Genre { get; set; }
    public Guid ConcurrencyToken { get; set; } = Guid.NewGuid();
}

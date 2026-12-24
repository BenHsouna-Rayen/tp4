namespace MovieRental.ViewModels;

public class GenreMovieCountVm
{
    public int GenreId { get; set; }
    public string GenreName { get; set; } = string.Empty;
    public int MovieCount { get; set; }
}

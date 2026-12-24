namespace MovieRental.ViewModels;

public class MovieListItemVm
{
    public string Name { get; set; } = string.Empty;
    public string GenreName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}

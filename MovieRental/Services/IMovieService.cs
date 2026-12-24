using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public interface IMovieService
{
    Task<List<Movie>> GetByGenreNameAsync(string genreName);
    Task<List<Movie>> GetAllOrderedAsync();
    Task<List<Movie>> GetByGenreIdAsync(int genreId);
    Task<(List<Movie> Items, int TotalCount, string Sql)> GetAvailableByGenrePagedAsync(
        int? genreId, string? sortOrder, int page, int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable);
    Task<bool> CanDeleteGenreAsync(int genreId);
    Task<List<Movie>> GetNeverRentedMoviesAsync();

    Task<Movie?> GetByIdAsync(int id);
    Task<List<Genre>> GetGenresAsync();
    Task AddAsync(Movie movie);
    Task UpdateAsync(Movie movie);
    Task DeleteAsync(int id);
    Task AddGenreAsync(Genre genre);
    Task DeleteGenreAsync(int id);
}
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public interface IMovieRepository : IGenericRepository<Movie,CatalogDbContext>
{
    Task<IEnumerable<Movie>> GetByGenreAsync(int genreId);
    Task<IEnumerable<Movie>> GetAvailableAsync();
}

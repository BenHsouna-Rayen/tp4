using Microsoft.EntityFrameworkCore;
using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class MovieRepository : GenericRepository<Movie,CatalogDbContext>, IMovieRepository
{
    public MovieRepository(CatalogDbContext context) : base(context) { }

    public async Task<IEnumerable<Movie>> GetByGenreAsync(int genreId) =>
        await _dbSet.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.GenreId == genreId)
            .ToListAsync();

    public async Task<IEnumerable<Movie>> GetAvailableAsync() =>
        await _dbSet.AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.IsAvailable)
            .ToListAsync();
}

using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class MovieService : IMovieService
{
    private readonly IUnitOfWork _uow;

    public MovieService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<List<Movie>> GetByGenreNameAsync(string genreName) =>
        _uow.Movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => m.Genre != null && m.Genre.Name == genreName)
            .ToListAsync();

    public Task<List<Movie>> GetAllOrderedAsync() =>
        _uow.Movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Genre!.Name)
            .ToListAsync();

    public async Task<List<Movie>> GetByGenreIdAsync(int genreId) =>
        (await _uow.Movies.GetByGenreAsync(genreId)).ToList();

    public async Task<(List<Movie> Items, int TotalCount, string Sql)> GetAvailableByGenrePagedAsync(
        int? genreId, string? sortOrder, int page, int pageSize)
    {
        IQueryable<Movie> query = _uow.Movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
           ;

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        query = sortOrder switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Name),
            "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };

        var totalCount = await query.CountAsync();
        var pagedQuery = query.Skip((page - 1) * pageSize).Take(pageSize);
        var sql = pagedQuery.ToQueryString();
        var items = await pagedQuery.ToListAsync();

        return (items, totalCount, sql);
    }

    public Task<List<MovieListItemVm>> GetMovieListAsync() =>
        _uow.Movies.Query()
            .AsNoTracking()
            .Select(m => new MovieListItemVm
            {
                Name = m.Name,
                GenreName = m.Genre != null ? m.Genre.Name : string.Empty,
                IsAvailable = m.IsAvailable
            })
            .ToListAsync();

    public Task<List<GenreMovieCountVm>> GetMovieCountByGenreAsync() =>
        _uow.Genres.Query()
            .AsNoTracking()
            .GroupJoin(
                _uow.Movies.Query().AsNoTracking(),
                g => g.Id,
                m => m.GenreId,
                (g, movies) => new GenreMovieCountVm
                {
                    GenreId = g.Id,
                    GenreName = g.Name,
                    MovieCount = movies.Count()
                })
            .OrderByDescending(x => x.MovieCount)
            .ToListAsync();

    public Task<List<Movie>> SearchAsync(string? keyword, int? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> query = _uow.Movies.Query().AsNoTracking().Include(m => m.Genre);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim().ToLower();
            query = query.Where(m => m.Name.ToLower().Contains(term));
        }

        if (genreId.HasValue)
            query = query.Where(m => m.GenreId == genreId.Value);

        if (onlyAvailable)
            query = query.Where(m => m.IsAvailable);

        return query.OrderBy(m => m.Name).ToListAsync();
    }

    public async Task<bool> CanDeleteGenreAsync(int genreId) =>
        !await _uow.Movies.Query().AnyAsync(m => m.GenreId == genreId);

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        var rentedMovieIds = await _uow.Rentals.Query()
            .AsNoTracking()
            .Select(r => r.MovieId)
            .Distinct()
            .ToListAsync();

        return await _uow.Movies.Query()
            .AsNoTracking()
            .Include(m => m.Genre)
            .Where(m => !rentedMovieIds.Contains(m.Id))
            .ToListAsync();
    }

    public Task<Movie?> GetByIdAsync(int id) =>
        _uow.Movies.Query().Include(m => m.Genre).FirstOrDefaultAsync(m => m.Id == id);

    public Task<List<Genre>> GetGenresAsync() =>
        _uow.Genres.Query().AsNoTracking().OrderBy(g => g.Name).ToListAsync();

    public async Task AddAsync(Movie movie)
    {
        await _uow.Movies.AddAsync(movie);
        await _uow.SaveChangesAsync();
    }

    public async Task UpdateAsync(Movie movie)
    {
        // Load the tracked entity: EF remembers the token currently stored in the database
        // as its "original value", which is what the UPDATE ... WHERE ConcurrencyToken = ? uses.
        var existing = await _uow.Movies.GetByIdAsync(movie.Id);
        if (existing is null || existing.ConcurrencyToken != movie.ConcurrencyToken)
            throw new DbUpdateConcurrencyException(
                "Le film a été modifié ou supprimé par un autre utilisateur.");

        existing.Name = movie.Name;
        existing.GenreId = movie.GenreId;
        existing.IsAvailable = movie.IsAvailable;
        existing.ConcurrencyToken = Guid.NewGuid();

        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var movie = await _uow.Movies.GetByIdAsync(id);
        if (movie is not null)
        {
            _uow.Movies.Remove(movie);
            await _uow.SaveChangesAsync();
        }
    }

    public async Task AddGenreAsync(Genre genre)
    {
        await _uow.Genres.AddAsync(genre);
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteGenreAsync(int id)
    {
        var genre = await _uow.Genres.GetByIdAsync(id);
        if (genre is not null)
        {
            _uow.Genres.Remove(genre);
            await _uow.SaveChangesAsync();
        }
    }
}
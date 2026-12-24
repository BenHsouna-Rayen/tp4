using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly CatalogDbContext _catalog;
    private readonly RentalDbContext _rental;

    public IMovieRepository Movies { get; }
    public IGenericRepository<Genre, CatalogDbContext> Genres { get; }
    public IGenericRepository<Customer, RentalDbContext> Customers { get; }
    public IGenericRepository<Rental, RentalDbContext> Rentals { get; }

    public UnitOfWork(CatalogDbContext catalog, RentalDbContext rental, IMovieRepository movies)
    {
        _catalog = catalog;
        _rental = rental;

        Movies = movies; // same scoped CatalogDbContext instance
        Genres = new GenericRepository<Genre, CatalogDbContext>(catalog);
        Customers = new GenericRepository<Customer, RentalDbContext>(rental);
        Rentals = new GenericRepository<Rental, RentalDbContext>(rental);
    }

    public async Task<int> SaveChangesAsync()
    {
        // One transaction per database. Nothing is committed unless both saves succeed;
        // if an exception is thrown, both transactions are disposed and rolled back.
        await using var catalogTx = await _catalog.Database.BeginTransactionAsync();
        await using var rentalTx = await _rental.Database.BeginTransactionAsync();

        // Catalogue first: it holds the concurrency token (Movie.ConcurrencyToken),
        // so a conflict is detected before anything is committed.
        var changes = await _catalog.SaveChangesAsync();
        changes += await _rental.SaveChangesAsync();

        await catalogTx.CommitAsync();
        await rentalTx.CommitAsync();
        return changes;
    }
}
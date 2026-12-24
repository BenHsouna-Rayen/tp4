using MovieRental.Data;
using MovieRental.Models;

namespace MovieRental.Repositories;

public interface IUnitOfWork
{
    // Catalogue database
    IMovieRepository Movies { get; }
    IGenericRepository<Genre, CatalogDbContext> Genres { get; }

    // Rental database
    IGenericRepository<Customer, RentalDbContext> Customers { get; }
    IGenericRepository<Rental, RentalDbContext> Rentals { get; }

    /// <summary>Commits all pending changes of both databases, or none of them.</summary>
    Task<int> SaveChangesAsync();
}
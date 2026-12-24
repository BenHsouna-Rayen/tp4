using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public class RentalService : IRentalService
{
    private readonly IUnitOfWork _uow;

    public RentalService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public Task<List<Customer>> GetCustomersAsync() =>
        _uow.Customers.Query().AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        var movie = await _uow.Movies.GetByIdAsync(movieId);
        if (movie is null)
            return new RentalResult(false, "Film introuvable.");

        if (!movie.IsAvailable)
            return new RentalResult(false, "Ce film n'est pas disponible.");

        var customerExists = await _uow.Customers.Query().AnyAsync(c => c.Id == customerId);
        if (!customerExists)
            return new RentalResult(false, "Client introuvable.");

        // Stage both changes (nothing is written yet)
        await _uow.Rentals.AddAsync(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });
        movie.IsAvailable = false;
        movie.ConcurrencyToken = Guid.NewGuid();

        try
        {
            // Single commit point: both databases or none
            await _uow.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Ce film vient d'être loué par un autre utilisateur.");
        }
        catch (Exception)
        {
            return new RentalResult(false, "Erreur lors de la location. L'opération a été annulée.");
        }

        return new RentalResult(true);
    }

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _uow.Rentals.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .ToListAsync();

        if (!rentals.Any())
            return new List<RentalHistoryItemVm>();

        var movieIds = rentals.Select(r => r.MovieId).Distinct().ToList();
        var movieTitles = await _uow.Movies.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return rentals.Select(r => new RentalHistoryItemVm
        {
            RentalId = r.Id,
            MovieId = r.MovieId,
            MovieTitle = movieTitles.TryGetValue(r.MovieId, out var title) ? title : "Film inconnu",
            RentedAt = r.RentedAt
        }).ToList();
    }

    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, int currentCustomerId)
    {
        var rental = await _uow.Rentals.Query()
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == rentalId && r.CustomerId == currentCustomerId);

        if (rental is null)
            return null;

        var title = await _uow.Movies.Query()
            .AsNoTracking()
            .Where(m => m.Id == rental.MovieId)
            .Select(m => m.Name)
            .FirstOrDefaultAsync() ?? "Film inconnu";

        return new RentalHistoryItemVm
        {
            RentalId = rental.Id,
            MovieId = rental.MovieId,
            MovieTitle = title,
            RentedAt = rental.RentedAt
        };
    }

    public Task<List<Rental>> GetLastRentalsAsync(int customerId, int n) =>
        _uow.Rentals.Query()
            .AsNoTracking()
            .Where(r => r.CustomerId == customerId)
            .OrderByDescending(r => r.RentedAt)
            .Take(n)
            .ToListAsync();

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        var grouped = await _uow.Rentals.Query()
            .AsNoTracking()
            .GroupBy(r => r.MovieId)
            .Select(g => new { MovieId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(top)
            .ToListAsync();

        var movieIds = grouped.Select(x => x.MovieId).ToList();
        var titles = await _uow.Movies.Query()
            .AsNoTracking()
            .Where(m => movieIds.Contains(m.Id))
            .ToDictionaryAsync(m => m.Id, m => m.Name);

        return grouped.Select(x => new MostRentedMovieVm
        {
            MovieId = x.MovieId,
            MovieTitle = titles.TryGetValue(x.MovieId, out var t) ? t : "Film inconnu",
            RentalCount = x.Count
        }).ToList();
    }

    public async Task<double> GetAverageRentalsPerCustomerAsync()
    {
        var counts = await _uow.Customers.Query()
            .AsNoTracking()
            .Select(c => c.Rentals.Count)
            .ToListAsync();

        return counts.Any() ? counts.Average() : 0;
    }
    public async Task<int> GetOrCreateCustomerAsync(string name, string? email)
    {
        // Idempotent : si un essai précédent a créé le client sans enregistrer le lien, on le réutilise
        if (!string.IsNullOrEmpty(email))
        {
            var existing = await _uow.Customers.Query().FirstOrDefaultAsync(c => c.Email == email);
            if (existing is not null) return existing.Id;
        }

        var customer = new Customer { Name = name, Email = email, MembershipTypeId = 1 }; // 1 = Pay as You Go
        await _uow.Customers.AddAsync(customer);
        await _uow.SaveChangesAsync();
        return customer.Id;
    }
    
}
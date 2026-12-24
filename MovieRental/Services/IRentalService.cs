using MovieRental.Models;
using MovieRental.ViewModels;

namespace MovieRental.Services;

public record RentalResult(bool Success, string? Error = null);

public interface IRentalService
{
    Task<List<Customer>> GetCustomersAsync();
    Task<RentalResult> RentAsync(int movieId, int customerId);
    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, int currentCustomerId);
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<double> GetAverageRentalsPerCustomerAsync();
    Task<int> GetOrCreateCustomerAsync(string name, string? email);
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly IRentalService _rentalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(IRentalService rentalService, UserManager<ApplicationUser> userManager)
    {
        _rentalService = rentalService;
        _userManager = userManager;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rent(int movieId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var customerId = await EnsureCustomerAsync(user);
        if (customerId is null)
        {
            TempData["Error"] = "Impossible de créer votre profil client. Réessayez.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        var result = await _rentalService.RentAsync(movieId, customerId.Value);
        if (!result.Success)
            TempData["Error"] = result.Error;
        else
            TempData["Success"] = "Film loué avec succès !";

        return RedirectToAction("Details", "Movie", new { id = movieId });
    }

    public async Task<IActionResult> MesLocations()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is null)
            return View(new List<MovieRental.ViewModels.RentalHistoryItemVm>());

        var history = await _rentalService.GetRentalHistoryAsync(user.CustomerId.Value);
        return View(history);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is null) return Forbid();

        var item = await _rentalService.GetRentalDetailsAsync(id, user.CustomerId.Value);
        if (item is null) return NotFound();

        return View(item);
    }
    
    private async Task<int?> EnsureCustomerAsync(ApplicationUser user)
    {
        if (user.CustomerId is not null) return user.CustomerId;

        try
        {
            var customerId = await _rentalService.GetOrCreateCustomerAsync(
                user.Email ?? user.UserName ?? "Client", user.Email);

            user.CustomerId = customerId;
            var result = await _userManager.UpdateAsync(user);
            return result.Succeeded ? customerId : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

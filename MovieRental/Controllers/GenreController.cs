using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MovieRental.Models;
using MovieRental.Services;

namespace MovieRental.Controllers;

[Authorize(Roles = "Admin")]
public class GenreController : Controller
{
    private readonly IMovieService _movieService;

    public GenreController(IMovieService movieService)
    {
        _movieService = movieService;
    }

    public async Task<IActionResult> Index()
    {
        var stats = await _movieService.GetMovieCountByGenreAsync();
        return View(stats);
    }

    public IActionResult Create() => View(new Genre());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Genre genre)
    {
        if (!ModelState.IsValid) return View(genre);
        await _movieService.AddGenreAsync(genre);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _movieService.CanDeleteGenreAsync(id))
        {
            TempData["Error"] = "Impossible de supprimer ce genre car des films y sont associés.";
            return RedirectToAction(nameof(Index));
        }

        await _movieService.DeleteGenreAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
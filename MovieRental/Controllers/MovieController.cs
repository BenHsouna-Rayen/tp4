using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;
using MovieRental.Services;

namespace MovieRental.Controllers;

public class MovieController : Controller
{
    private readonly IMovieService _movieService;
    private readonly IReviewRepository _reviewRepo;

    public MovieController(IMovieService movieService, IReviewRepository reviewRepo)
    {
        _movieService = movieService;
        _reviewRepo = reviewRepo;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index(int? genreId, string? sortOrder, string? keyword, bool onlyAvailable = false, int page = 1)
    {
        ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name", genreId);
        ViewBag.CurrentSort = sortOrder;
        ViewBag.Keyword = keyword;
        ViewBag.OnlyAvailable = onlyAvailable;
        ViewBag.GenreId = genreId;

        if (!string.IsNullOrWhiteSpace(keyword) || onlyAvailable)
        {
            var results = await _movieService.SearchAsync(keyword, genreId, onlyAvailable);
            ViewBag.Page = 1;
            ViewBag.TotalPages = 1;
            return View(results);
        }

        const int pageSize = 10;
        var (items, totalCount, sql) = await _movieService.GetAvailableByGenrePagedAsync(genreId, sortOrder, page, pageSize);
        ViewBag.Page = page;
        ViewBag.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        ViewBag.Sql = sql;

        return View(items);
    }

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        ViewBag.Reviews = await _reviewRepo.GetByMovieAsync(id);
        return View(movie);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReview(int movieId, int rating, string comment)
    {
        if (rating < 1 || rating > 5 || string.IsNullOrWhiteSpace(comment))
        {
            TempData["Error"] = "La note doit être entre 1 et 5 et le commentaire est requis.";
            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        await _reviewRepo.AddAsync(new Review
        {
            MovieId = movieId,
            Rating = rating,
            Comment = comment.Trim()
        });

        TempData["Success"] = "Avis ajouté.";
        return RedirectToAction(nameof(Details), new { id = movieId });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name");
        return View(new Movie());
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Movie movie)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        await _movieService.AddAsync(movie);
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();

        ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name", movie.GenreId);
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Movie movie)
    {
        if (id != movie.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        try
        {
            await _movieService.UpdateAsync(movie);
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty,
                "Ce film a été modifié ou supprimé par un autre utilisateur. Rechargez la page et réessayez.");
            ViewBag.Genres = new SelectList(await _movieService.GetGenresAsync(), "Id", "Name", movie.GenreId);
            return View(movie);
        }

        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var movie = await _movieService.GetByIdAsync(id);
        if (movie is null) return NotFound();
        return View(movie);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await _movieService.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
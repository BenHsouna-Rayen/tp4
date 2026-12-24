using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MovieRental.Models;

namespace MovieRental.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IOptions<MongoDbSettings> options)
    {
        var client = new MongoClient(options.Value.ConnectionString);
        _reviews = client.GetDatabase(options.Value.DatabaseName)
            .GetCollection<Review>("reviews");
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId).ToListAsync();

    public Task AddAsync(Review review) =>
        _reviews.InsertOneAsync(review);
}

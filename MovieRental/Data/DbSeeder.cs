using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Data;

public static class DbSeeder
{
    public static async Task SeedAllAsync(IServiceProvider services, IConfiguration config)
    {
        var catalog = services.GetRequiredService<CatalogDbContext>();
        var rental = services.GetRequiredService<RentalDbContext>();
        var identity = services.GetRequiredService<AppIdentityDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var reviewRepo = services.GetRequiredService<IReviewRepository>();

        // 1. Apply migrations
        await catalog.Database.MigrateAsync();
        await rental.Database.MigrateAsync();
        await identity.Database.MigrateAsync();

        // 2. Seed Roles
        string[] roles = ["Admin", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 3. Seed Movies (if empty)
        if (!await catalog.Movies.AnyAsync())
        {
            catalog.Movies.AddRange(
                new Movie { Name = "Inception", GenreId = 4, IsAvailable = true },
                new Movie { Name = "Interstellar", GenreId = 4, IsAvailable = false },
                new Movie { Name = "The Dark Knight", GenreId = 1, IsAvailable = false },
                new Movie { Name = "Mad Max: Fury Road", GenreId = 1, IsAvailable = true },
                new Movie { Name = "The Godfather", GenreId = 3, IsAvailable = true },
                new Movie { Name = "Forrest Gump", GenreId = 3, IsAvailable = true },
                new Movie { Name = "Superbad", GenreId = 2, IsAvailable = true },
                new Movie { Name = "The Hangover", GenreId = 2, IsAvailable = true }
            );
            await catalog.SaveChangesAsync();
        }

        // 4. Seed Customers (if empty)
        if (!await rental.Customers.AnyAsync())
        {
            rental.Customers.AddRange(
                new Customer { Name = "Alice Ben Ali", Email = "alice@movierental.local", MembershipTypeId = 2 },
                new Customer { Name = "Karim Trabelsi", Email = "karim@movierental.local", MembershipTypeId = 4 }
            );
            await rental.SaveChangesAsync();
        }

        var aliceCustomer = await rental.Customers.FirstAsync(c => c.Email == "alice@movierental.local");
        var karimCustomer = await rental.Customers.FirstAsync(c => c.Email == "karim@movierental.local");

        // 5. Seed Identity Users (Admin + 2 Customers linked via CustomerId)
        var adminEmail = config["AdminSeed:Email"] ?? "admin@movierental.local";
        var adminPassword = config["AdminSeed:Password"] ?? "Admin123";
        await EnsureUserAsync(userManager, adminEmail, adminPassword, "Sousse", null, "Admin");

        await EnsureUserAsync(userManager, "alice@movierental.local", "User123", "Tunis", aliceCustomer.Id, "Customer");
        await EnsureUserAsync(userManager, "karim@movierental.local", "User123", "Sousse", karimCustomer.Id, "Customer");

        // 6. Seed Rentals (if empty)
        if (!await rental.Rentals.AnyAsync())
        {
            var interstellar = await catalog.Movies.FirstOrDefaultAsync(m => m.Name == "Interstellar");
            var darkKnight = await catalog.Movies.FirstOrDefaultAsync(m => m.Name == "The Dark Knight");
            var inception = await catalog.Movies.FirstOrDefaultAsync(m => m.Name == "Inception");

            if (interstellar != null)
                rental.Rentals.Add(new Rental { MovieId = interstellar.Id, CustomerId = aliceCustomer.Id, RentedAt = DateTime.UtcNow.AddDays(-5) });

            if (darkKnight != null)
                rental.Rentals.Add(new Rental { MovieId = darkKnight.Id, CustomerId = karimCustomer.Id, RentedAt = DateTime.UtcNow.AddDays(-2) });

            if (inception != null)
                rental.Rentals.Add(new Rental { MovieId = inception.Id, CustomerId = aliceCustomer.Id, RentedAt = DateTime.UtcNow.AddDays(-10) });

            await rental.SaveChangesAsync();
        }

        // 7. Seed MongoDB Reviews (if none exist for the first movie)
        try
        {
            var inception = await catalog.Movies.FirstOrDefaultAsync(m => m.Name == "Inception");
            if (inception != null)
            {
                var existing = await reviewRepo.GetByMovieAsync(inception.Id);
                if (!existing.Any())
                {
                    await reviewRepo.AddAsync(new Review
                    {
                        MovieId = inception.Id,
                        Rating = 5,
                        Comment = "Chef-d'œuvre absolu, scénario brillant !",
                        CreatedAt = DateTime.UtcNow.AddDays(-4)
                    });
                    await reviewRepo.AddAsync(new Review
                    {
                        MovieId = inception.Id,
                        Rating = 4,
                        Comment = "Très bon film mais il faut bien suivre.",
                        CreatedAt = DateTime.UtcNow.AddDays(-1)
                    });
                }
            }

            var darkKnight = await catalog.Movies.FirstOrDefaultAsync(m => m.Name == "The Dark Knight");
            if (darkKnight != null)
            {
                var existing = await reviewRepo.GetByMovieAsync(darkKnight.Id);
                if (!existing.Any())
                {
                    await reviewRepo.AddAsync(new Review
                    {
                        MovieId = darkKnight.Id,
                        Rating = 5,
                        Comment = "Heath Ledger est incroyable en Joker.",
                        CreatedAt = DateTime.UtcNow.AddDays(-2)
                    });
                }
            }
        }
        catch (Exception ex)
        {
            // Doesn't crash app startup if MongoDB isn't running yet
            Console.WriteLine($"[Seed] MongoDB reviews skipped: {ex.Message}");
        }
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string city,
        int? customerId,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = city,
                CustomerId = customerId
            };
            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
                await userManager.AddToRoleAsync(user, role);
        }
        else if (user.CustomerId != customerId && customerId.HasValue)
        {
            user.CustomerId = customerId;
            await userManager.UpdateAsync(user);
        }
    }
}

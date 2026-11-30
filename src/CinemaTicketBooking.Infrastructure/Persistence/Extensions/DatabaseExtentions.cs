using CinemaTicketBooking.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CinemaTicketBooking.Infrastructure.Persistence.Extensions;

public static class DatabaseExtentions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var services = scope.ServiceProvider;

        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (string.Equals(
            app.Environment.EnvironmentName,
            "Testing",
            StringComparison.OrdinalIgnoreCase))
        {
            await dbContext.Database.EnsureDeletedAsync();
            await dbContext.Database.EnsureCreatedAsync();
        }
        else
        {
            await dbContext.Database.MigrateAsync();
        }

        var userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager =
            services.GetRequiredService<RoleManager<ApplicationRole>>();

        await IdentitySeeder.SeedAsync(
            dbContext,
            userManager,
            roleManager);

        await SeedDataAsync(dbContext);
    }

    private static async Task SeedDataAsync(AppDbContext dbContext)
    {
        await SeedCinemaDataAsync(dbContext);

        await dbContext.SaveChangesAsync();
    }

    private static async Task SeedCinemaDataAsync(AppDbContext db)
    {
        var cinemas = await db.Cinemas
            .ToListAsync();

        if (cinemas.Any())
            return;

        var cinema1 = Cinema.Create(
            "CGV Vincom Mỹ Đình",
            "https://picsum.photos/seed/cgv1/600/400",
            "Vincom Plaza Mỹ Đình, Nam Từ Liêm, Hà Nội"
        );

        var cinema2 = Cinema.Create(
            "Lotte Cinema Keangnam",
            "https://picsum.photos/seed/lotte1/600/400",
            "Keangnam Landmark 72, Nam Từ Liêm, Hà Nội"
        );

        var cinema3 = Cinema.Create(
            "Beta Cinemas Mỹ Đình",
            "https://picsum.photos/seed/beta1/600/400",
            "Golden Palace, Mễ Trì, Nam Từ Liêm, Hà Nội"
        );

        var cinema4 = Cinema.Create(
            "CGV Aeon Hà Đông",
            "https://picsum.photos/seed/cgv2/600/400",
            "Aeon Mall Hà Đông, Hà Nội"
        );

        var cinema5 = Cinema.Create(
            "Galaxy Nguyễn Du",
            "https://picsum.photos/seed/galaxy1/600/400",
            "116 Nguyễn Du, Hai Bà Trưng, Hà Nội"
        );

        db.Cinemas.AddRange(cinema1, cinema2, cinema3, cinema4, cinema5);

        var movie1 = Movie.Create(
            "Spider-Man: No Way Home",
            "Peter Parker phải đối mặt với những hậu quả nguy hiểm sau khi danh tính Spider-Man bị tiết lộ.",
            "https://image.tmdb.org/t/p/w600_and_h900_bestv2/1g0dhYtq4irTY1GPXvft6k4YLjm.jpg",
            "Marvel Studios",
            "Jon Watts",
            "https://www.youtube.com/watch?v=JfVOs4VSpmA",
            148,
            MovieGenre.Action,
           DateOnly.FromDateTime(DateTime.UtcNow),
        null
        );

        var movie2 = Movie.Create(
            "Dune: Part Two",
            "Paul Atreides hợp tác với Chani và người Fremen để trả thù những kẻ đã hủy hoại gia đình mình.",
            "https://image.tmdb.org/t/p/w600_and_h900_bestv2/1pdfLvkbY9ohJlCjQH2CZjjYVvJ.jpg",
            "Legendary Pictures",
            "Denis Villeneuve",
            "https://www.youtube.com/watch?v=Way9Dexny3w",
            166,
            MovieGenre.SciFi,
            DateOnly.FromDateTime(DateTime.UtcNow),
            null
        );

        var movie3 = Movie.Create(
            "The Batman",
            "Batman điều tra những vụ án bí ẩn tại Gotham và đối đầu với Riddler.",
            "https://image.tmdb.org/t/p/w600_and_h900_bestv2/74xTEgt7R36Fpooo50r9T25onhq.jpg",
            "Warner Bros.",
            "Matt Reeves",
            "https://www.youtube.com/watch?v=mqqft2x_Aa4",
            176,
            MovieGenre.Crime,
           DateOnly.FromDateTime(DateTime.UtcNow),
            null
        );

        var movie4 = Movie.Create(
            "Avatar: The Way of Water",
            "Gia đình Sully chiến đấu để bảo vệ Pandora trước sự trở lại của con người.",
            "https://image.tmdb.org/t/p/w600_and_h900_bestv2/t6HIqrRAclMCA60NsSmeqe9RmNV.jpg",
            "20th Century Studios",
            "James Cameron",
            "https://www.youtube.com/watch?v=d9MyW72ELq0",
            192,
            MovieGenre.Fantasy,
            DateOnly.FromDateTime(DateTime.UtcNow),
            null
        );

        var movie5 = Movie.Create(
            "Oppenheimer",
            "Câu chuyện về J. Robert Oppenheimer và quá trình phát triển bom nguyên tử.",
            "https://image.tmdb.org/t/p/w600_and_h900_bestv2/8Gxv8gSFCU0XGDykEGv7zR1n2ua.jpg",
            "Universal Pictures",
            "Christopher Nolan",
            "https://www.youtube.com/watch?v=uYPbbksJxIg",
            180,
            MovieGenre.Drama,
            DateOnly.FromDateTime(DateTime.UtcNow),
            null
        );

        db.Movies.AddRange(movie1, movie2, movie3, movie4, movie5);

        var concession1 = Concession.Create(
            "Combo Bắp Nước Ngọt",
            79000,
            "https://www.cgv.vn/media/catalog/product/cache/1/image/800x800/602f0fa2c1f0d1ba5e241f914e856ff9/c/o/combo_bap_nuoc.png"
        );

        var concession2 = Concession.Create(
            "Bắp Rang Bơ Caramel",
            45000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/8/89/Caramel_popcorn.jpg/640px-Caramel_popcorn.jpg"
        );

        var concession3 = Concession.Create(
            "Bắp Rang Phô Mai",
            50000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/6/6f/Popcorn.jpg/640px-Popcorn.jpg"
        );

        var concession4 = Concession.Create(
            "Pepsi Ly Lớn",
            35000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/9/9f/Pepsi_can_2020.png/640px-Pepsi_can_2020.png"
        );

        var concession5 = Concession.Create(
            "Coca Cola Ly Lớn",
            35000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/c/ce/Coca-Cola_bottle.jpg/640px-Coca-Cola_bottle.jpg"
        );

        var concession6 = Concession.Create(
            "Combo Couple (2 Nước + Bắp Lớn)",
            129000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/8/89/Caramel_popcorn.jpg/640px-Caramel_popcorn.jpg"
        );

        var concession7 = Concession.Create(
            "Hot Dog Xúc Xích",
            55000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/5/5a/Hot_dog_with_mustard.png/640px-Hot_dog_with_mustard.png"
        );

        var concession8 = Concession.Create(
            "Nachos Phô Mai",
            65000,
            "https://upload.wikimedia.org/wikipedia/commons/thumb/5/55/Nachos_with_cheese.jpg/640px-Nachos_with_cheese.jpg"
        );

        db.Concessions.AddRange(concession1, concession2, concession3, concession4, concession5, concession6, concession7, concession8);

        await db.SaveChangesAsync();
    }
}

namespace CinemaTicketBooking.Domain.Entities;

public class Movie : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;

    public string Description { get; private set; } = string.Empty;

    public string ImageUrl { get; private set; } = string.Empty;

    public string Studio { get; private set; } = string.Empty;

    public string Director { get; private set; } = string.Empty;

    public string? OfficialTrailerUrl { get; private set; }

    public int Duration { get; private set; }

    public DateOnly ReleaseDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public MovieGenre Genre { get; private set; }

    public static Movie Create(
        string name,
        string description,
        string imageUrl,
        string studio,
        string director,
        string? officialTrailerUrl,
        int duration,
        MovieGenre genre,
        DateOnly releaseDate,
        DateOnly? endDate)
    {
        ValidateMovie(name, description, imageUrl, studio, director, duration);

        ValidateReleasePeriod(releaseDate, endDate);

        var movie = new Movie
        {
            Name = name,
            Description = description,
            ImageUrl = imageUrl,
            Studio = studio,
            Director = director,
            OfficialTrailerUrl = officialTrailerUrl,
            Duration = duration,
            Genre = genre,
            ReleaseDate = releaseDate,
            EndDate = endDate,
        };

        return movie;
    }

    public void Update(
        string name,
        string description,
        string imageUrl,
        string studio,
        string director,
        string? officialTrailerUrl,
        int duration,
        MovieGenre genre)
    {
        ValidateMovie(name, description, imageUrl, studio, director, duration);

        Name = name;
        Description = description;
        ImageUrl = imageUrl;
        Studio = studio;
        Director = director;
        OfficialTrailerUrl = officialTrailerUrl;
        Duration = duration;
        Genre = genre;
    }

    public void UpdateReleasePeriod(DateOnly releaseDate, DateOnly? endDate)
    {
        ValidateReleasePeriod(releaseDate, endDate);

        ReleaseDate = releaseDate;
        EndDate = endDate;
    }

    public MovieStatus GetStatus(DateOnly currentDate)
    {
        if (currentDate < ReleaseDate)
            return MovieStatus.Upcoming;

        if (EndDate.HasValue &&
            currentDate > EndDate.Value)
            return MovieStatus.NoShow;

        return MovieStatus.NowShowing;
    }

    private static void ValidateMovie(
        string name,
        string description,
        string imageUrl,
        string studio,
        string director,
        int duration)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException(
                "Movie name cannot be empty.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException(
                "Movie description cannot be empty.");

        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new DomainException(
                "Movie thumbnail URL cannot be empty.");

        if (string.IsNullOrWhiteSpace(studio))
            throw new DomainException(
                "Movie studio cannot be empty.");

        if (string.IsNullOrWhiteSpace(director))
            throw new DomainException(
                "Movie director cannot be empty.");

        if (duration <= 0)
            throw new DomainException(
                "Movie duration must be greater than zero.");
    }

    private static void ValidateReleasePeriod(DateOnly releaseDate, DateOnly? endDate)
    {
        if (endDate.HasValue && endDate < releaseDate)
            throw new DomainException(
                "Movie end date must be after release date.");
    }
}
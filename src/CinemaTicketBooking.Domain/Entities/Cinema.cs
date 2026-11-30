namespace CinemaTicketBooking.Domain.Entities;

public class Cinema : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;

    public string ImageUrl { get; private set; } = string.Empty;

    public string Address { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public static Cinema Create(
        string name,
        string imageUrl,
        string address)
    {
        ValidateCinema(name, imageUrl, address);

        var cinema = new Cinema
        {
            Name = name,
            ImageUrl = imageUrl,
            Address = address,
            IsActive = true
        };

        return cinema;
    }

    public void Update(
        string name,
        string imageUrl,
        string address)
    {
        ValidateCinema(name, imageUrl, address);

        Name = name;
        ImageUrl = imageUrl;
        Address = address;
    }

    public void Activate()
    {
        if (IsActive)
            return;

        IsActive = true;
    }

    public void Deactivate()
    {
        if (!IsActive)
            return;

        IsActive = false;
    }

    private static void ValidateCinema(string name, string imageUrl, string address)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Cinema name is required.");

        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new DomainException("Cinema image URL is required.");

        if (string.IsNullOrWhiteSpace(address))
            throw new DomainException("Cinema address is required.");
    }
}

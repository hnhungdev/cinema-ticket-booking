namespace CinemaTicketBooking.Domain.Entities;

public class Concession : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public string ImageUrl { get; private set; } = string.Empty;
    
    public bool IsActive { get; private set; }

    public static Concession Create(
        string name,
        decimal price,
        string imageUrl)
    {
        ValidateConcession(name, price, imageUrl);

        var concession = new Concession
        {
            Name = name,
            Price = price,
            ImageUrl = imageUrl,
            IsActive = true
        };

        return concession;
    }

    public void Update(
        string name,
        decimal price,
        string imageUrl)
    {
        ValidateConcession(name, price, imageUrl);

        Name = name;
        Price = price;
        ImageUrl = imageUrl;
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

    private static void ValidateConcession(string name, decimal price, string imageUrl)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Concession name is required.");

        if (price < 0)
            throw new DomainException("Concession price cannot be negative.");

        if (string.IsNullOrWhiteSpace(imageUrl))
            throw new DomainException("Concession image URL is required.");
    }
}

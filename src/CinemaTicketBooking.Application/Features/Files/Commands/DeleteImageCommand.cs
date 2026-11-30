namespace CinemaTicketBooking.Application.Features.Files.Commands;

public class DeleteImageCommand : ICommand
{
    public string ObjectKey { get; set; } = string.Empty;
}

public class DeleteImageCommandHandler(IFileStorageService fileStorage) : ICommandHandler<DeleteImageCommand>
{
    public async Task Handle(DeleteImageCommand command, CancellationToken ct)
    {
        await fileStorage.DeleteAsync(command.ObjectKey, ct);
    }
}
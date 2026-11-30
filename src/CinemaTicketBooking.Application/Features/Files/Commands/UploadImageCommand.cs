namespace CinemaTicketBooking.Application.Features.Files.Commands;

public class UploadImageCommand : ICommand<string>
{
    public required string Group { get; set; }
    public required Stream FileStream { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public long FileSize { get; set; }
}

public class UploadImageCommandHandler(IFileStorageService fileStorage) : ICommandHandler<UploadImageCommand, string>
{
    public async Task<string> Handle(UploadImageCommand command, CancellationToken ct)
    {
        var extension = Path.GetExtension(command.FileName);
        var objectKey = $"{command.Group}/{Guid.NewGuid()}{extension}";

        var uploaded = await fileStorage.UploadAsync(new UploadFileRequest
        {
            Stream = command.FileStream,
            ObjectKey = objectKey,
            ContentType = command.ContentType,
            Size = command.FileSize,
            IsPublic = true
        }, ct);

        return uploaded.Url;
    }
}

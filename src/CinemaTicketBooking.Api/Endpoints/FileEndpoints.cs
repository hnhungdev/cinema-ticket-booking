using CinemaTicketBooking.Api.Extensions;
using CinemaTicketBooking.Application.Common.Exceptions;
using CinemaTicketBooking.Application.Features.Files.Commands;

public class FileEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/files")
            .WithTags("Files")
            .RequireAuthorization(PermissionNames.FilesManage);

        group.MapPost("/upload", UploadFileAsync)
            .DisableAntiforgery();
    }

    private static async Task<IResult> UploadFileAsync(
        ISender sender,
        IFormFile file,
        CancellationToken ct)
    {
        var error = FileUploadValidator.ValidateImageFile(file);

        if (error is not null)
        {
            throw new ClientValidationException(error);
        }

        await using var stream = file.OpenReadStream();

        var command = new UploadImageCommand
        {
            Group = "images",
            FileStream = stream,
            FileName = file.FileName,
            ContentType = file.ContentType,
            FileSize = file.Length
        };

        var result = await sender.Send(command);
        return Results.Ok(result);
    }
}
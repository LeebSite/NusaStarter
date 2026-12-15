using FluentValidation;
using MediatR;
using NusaStarter.Application.Common.Interfaces;
using NusaStarter.Application.Common.Models;

namespace NusaStarter.Application.Features.Files;

public record UploadFileCommand(string FileName, string ContentType, byte[] Content)
    : IRequest<Result<StoredFile>>;

public class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    public UploadFileCommandValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Content).NotEmpty();
    }
}

public class UploadFileCommandHandler : IRequestHandler<UploadFileCommand, Result<StoredFile>>
{
    private readonly IFileStorageService _storage;

    public UploadFileCommandHandler(IFileStorageService storage)
    {
        _storage = storage;
    }

    public async Task<Result<StoredFile>> Handle(UploadFileCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var stored = await _storage.SaveAsync(
                request.FileName, request.ContentType, request.Content, cancellationToken);
            return Result<StoredFile>.Success(stored);
        }
        catch (InvalidOperationException ex)
        {
            return Result<StoredFile>.Failure(Error.Validation(ex.Message));
        }
    }
}

namespace NusaStarter.Application.Common.Interfaces;

public record StoredFile(string FileName, string RelativePath, long Size, string ContentType);

public interface IFileStorageService
{
    Task<StoredFile> SaveAsync(
        string originalFileName, string contentType, byte[] content,
        CancellationToken cancellationToken = default);
}

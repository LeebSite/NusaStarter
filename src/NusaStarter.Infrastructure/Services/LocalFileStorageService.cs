using Microsoft.Extensions.Configuration;
using NusaStarter.Application.Common.Interfaces;

namespace NusaStarter.Infrastructure.Services;

// Penyimpanan file lokal yang lengkap untuk development dan server kecil.
// Untuk S3-compatible, buat implementasi IFileStorageService baru
// dengan konfigurasi Storage:S3:* yang didokumentasikan di docs.
public class LocalFileStorageService : IFileStorageService
{
    private readonly IConfiguration _config;

    public LocalFileStorageService(IConfiguration config)
    {
        _config = config;
    }

    public async Task<StoredFile> SaveAsync(
        string originalFileName, string contentType, byte[] content,
        CancellationToken cancellationToken = default)
    {
        if (content.Length == 0)
        {
            throw new InvalidOperationException("File kosong.");
        }

        var maxSizeMb = int.TryParse(_config["Storage:MaxSizeMb"], out var parsed) ? parsed : 5;
        if (content.Length > maxSizeMb * 1024L * 1024L)
        {
            throw new InvalidOperationException($"Ukuran file melebihi batas {maxSizeMb} MB.");
        }

        var extension = Path.GetExtension(originalFileName).ToLowerInvariant();
        var allowed = _config.GetSection("Storage:AllowedExtensions").Get<string[]>();
        if (allowed is null || allowed.Length == 0)
        {
            allowed = [".jpg", ".jpeg", ".png", ".webp", ".pdf", ".txt"];
        }
        if (!allowed.Contains(extension, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Ekstensi file tidak diizinkan.");
        }

        var root = _config["Storage:LocalPath"] ?? "uploads";
        Directory.CreateDirectory(root);

        // Nama file dibuat baru supaya nama dari client tidak bisa
        // dipakai untuk path traversal atau menimpa file lain.
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(root, fileName);
        await File.WriteAllBytesAsync(fullPath, content, cancellationToken);

        return new StoredFile(fileName, Path.Combine(root, fileName), content.Length, contentType);
    }
}

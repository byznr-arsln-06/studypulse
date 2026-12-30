using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StudyPulse.Application.Common.Exceptions;
using StudyPulse.Application.Common.Interfaces;
using StudyPulse.Application.Common.Models;
using StudyPulse.Domain.Entities.Notes;

namespace StudyPulse.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    private static readonly HashSet<string> AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];
    private static readonly HashSet<string> AllowedContentTypes = ["image/jpeg", "image/png", "image/webp", "application/pdf"];
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private readonly IAppDbContext _dbContext;
    private readonly string _rootDirectory;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(
        IAppDbContext dbContext,
        IConfiguration configuration,
        ILogger<LocalFileStorageService> logger)
    {
        _dbContext = dbContext;
        _rootDirectory = configuration["Storage:LocalPath"]
            ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "uploads");
        _logger = logger;
    }

    public async Task<StoredFileResult> SaveAsync(
        Guid ownerUserId,
        FileUploadPayload file,
        CancellationToken cancellationToken = default)
    {
        ValidateFile(file);

        Directory.CreateDirectory(_rootDirectory);
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var storageKey = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(_rootDirectory, storageKey);

        await using (var destination = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await file.Content.CopyToAsync(destination, cancellationToken);
        }

        var entity = new FileAttachment
        {
            OwnerUserId = ownerUserId,
            OriginalFileName = Path.GetFileName(file.FileName),
            StorageKey = storageKey,
            ContentType = file.ContentType,
            SizeBytes = file.SizeBytes
        };

        _dbContext.FileAttachments.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Dosya depolandı: {FileId}, Sahibi: {OwnerUserId}", entity.Id, ownerUserId);
        return new StoredFileResult(entity.Id, entity.OriginalFileName, entity.ContentType, entity.SizeBytes);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenReadAsync(
        Guid fileId,
        CancellationToken cancellationToken = default)
    {
        var attachment = await _dbContext.FileAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == fileId, cancellationToken)
            ?? throw new NotFoundException("Dosya bulunamadı.");

        var fullPath = Path.Combine(_rootDirectory, Path.GetFileName(attachment.StorageKey));
        if (!File.Exists(fullPath))
        {
            throw new NotFoundException("Dosya fiziksel depoda bulunamadı.");
        }

        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        return (stream, attachment.ContentType, attachment.OriginalFileName);
    }

    public async Task DeleteAsync(Guid fileId, Guid requesterUserId, CancellationToken cancellationToken = default)
    {
        var attachment = await _dbContext.FileAttachments
            .FirstOrDefaultAsync(f => f.Id == fileId && f.OwnerUserId == requesterUserId, cancellationToken);

        if (attachment is null)
        {
            return;
        }

        var fullPath = Path.Combine(_rootDirectory, Path.GetFileName(attachment.StorageKey));
        _dbContext.FileAttachments.Remove(attachment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static void ValidateFile(FileUploadPayload file)
    {
        if (string.IsNullOrWhiteSpace(file.FileName) || string.IsNullOrWhiteSpace(file.ContentType))
        {
            throw new ValidationAppException("Dosya adı ve içerik türü zorunludur.");
        }

        if (file.SizeBytes is <= 0 or > MaxFileSizeBytes)
        {
            throw new ValidationAppException("Dosya boyutu 0 ile 5 MB arasında olmalıdır.");
        }

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext) || !AllowedContentTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            throw new ValidationAppException("Yalnızca JPG, PNG, WEBP veya PDF dosyaları yüklenebilir.");
        }
    }
}

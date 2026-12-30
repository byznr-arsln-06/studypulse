namespace StudyPulse.Application.Common.Models;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record FileUploadPayload(
    string FileName,
    string ContentType,
    long SizeBytes,
    Stream Content);

public sealed record StoredFileResult(
    Guid FileId,
    string OriginalFileName,
    string ContentType,
    long SizeBytes);

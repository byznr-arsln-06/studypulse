using System.ComponentModel.DataAnnotations;
using StudyPulse.Domain.Enums;

namespace StudyPulse.Application.Modules.Notes.DTOs;

public sealed record StudyNoteDto(
    Guid Id,
    Guid? SubjectId,
    string? SubjectName,
    Guid? TopicId,
    string? TopicName,
    string Title,
    string MarkdownContent,
    IReadOnlyList<string> Tags,
    bool IsPinned,
    DateTime UpdatedAtUtc);

public sealed record UpsertNoteRequest(
    Guid? SubjectId,
    Guid? TopicId,
    [Required(ErrorMessage = "Not başlığı zorunludur."), StringLength(200, MinimumLength = 2)] string Title,
    [Required(ErrorMessage = "Not içeriği zorunludur.")] string MarkdownContent,
    IReadOnlyList<string>? Tags,
    bool IsPinned);

public sealed record StudyResourceDto(
    Guid Id,
    Guid? SubjectId,
    string? SubjectName,
    string Title,
    ResourceType Type,
    string? UrlOrLocation,
    int TotalUnits,
    int CompletedUnits,
    decimal CompletionPercent);

public sealed record UpsertResourceRequest(
    Guid? SubjectId,
    [Required(ErrorMessage = "Kaynak adı zorunludur."), StringLength(200, MinimumLength = 2)] string Title,
    ResourceType Type,
    [StringLength(500)] string? UrlOrLocation,
    [Range(1, 50000)] int TotalUnits,
    [Range(0, 50000)] int CompletedUnits);

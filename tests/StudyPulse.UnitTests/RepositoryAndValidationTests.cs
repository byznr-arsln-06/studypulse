using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Domain.Entities.Curriculum;
using StudyPulse.Domain.Enums;
using StudyPulse.Infrastructure.Persistence;
using StudyPulse.Infrastructure.Persistence.Repositories;

namespace StudyPulse.UnitTests;

public sealed class RepositoryAndValidationTests
{
    private static AppDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"StudyPulse_Repo_{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task GenericRepository_ShouldAddGetListAndRemoveEntity()
    {
        await using var db = CreateInMemoryDb();
        var repo = new EfGenericRepository<Subject>(db);

        var subject = new Subject
        {
            ExamType = ExamType.Yks,
            ScoreBranch = ScoreBranch.YksSay,
            Name = "Deneme Fizik",
            ColorHex = "#2563EB",
            IsSystemTemplate = false
        };

        await repo.AddAsync(subject);
        await repo.SaveChangesAsync();

        var loaded = await repo.GetByIdAsync(subject.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Deneme Fizik", loaded.Name);

        var list = await repo.ListAsync(s => s.ExamType == ExamType.Yks);
        Assert.Single(list);

        repo.Remove(subject);
        await repo.SaveChangesAsync();

        Assert.False(await repo.AnyAsync(s => s.Id == subject.Id));
    }

    [Fact]
    public void RegisterRequest_ShouldDeclareRequiredAndEmailAnnotations_OnPrimaryConstructorParameters()
    {
        var ctor = typeof(RegisterRequest).GetConstructors().Single();
        var fullNameParam = ctor.GetParameters().Single(p => p.Name == "FullName");
        var emailParam = ctor.GetParameters().Single(p => p.Name == "Email");
        var passwordParam = ctor.GetParameters().Single(p => p.Name == "Password");

        Assert.True(fullNameParam.IsDefined(typeof(RequiredAttribute), inherit: false));
        Assert.True(emailParam.IsDefined(typeof(EmailAddressAttribute), inherit: false));
        Assert.True(passwordParam.IsDefined(typeof(StringLengthAttribute), inherit: false));
    }
}

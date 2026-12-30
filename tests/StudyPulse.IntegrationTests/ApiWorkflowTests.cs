using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudyPulse.Application.Modules.Coaching.DTOs;
using StudyPulse.Application.Modules.Identity.DTOs;
using StudyPulse.Application.Modules.Practice.DTOs;
using StudyPulse.Domain.Enums;
using StudyPulse.Infrastructure.Persistence;

namespace StudyPulse.IntegrationTests;

public sealed class StudyPulseWebFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"StudyPulse_Int_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", string.Empty);
        builder.UseSetting("Jwt:SigningKey", "IntegrationTestOnlySigningKey_AtLeast32Chars_123456!");
        builder.UseSetting("Jwt:Issuer", "StudyPulse.Api");
        builder.UseSetting("Jwt:Audience", "StudyPulse.Web");
        builder.UseSetting("SeedAdmin:Email", "admin@studypulse.test");
        builder.UseSetting("SeedAdmin:Password", "Admin123!");
        builder.UseSetting("SeedDemo:StudentEmail", "ogrenci@studypulse.test");
        builder.UseSetting("SeedDemo:StudentPassword", "Ogrenci123!");

        builder.ConfigureServices(services =>
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }
}

public sealed class ApiWorkflowTests : IClassFixture<StudyPulseWebFactory>
{
    private readonly StudyPulseWebFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiWorkflowTests(StudyPulseWebFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthCheck_ShouldReturnHealthy()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task StudentRegistration_CurriculumAndMockExamNetFlow_ShouldWorkEndToEnd()
    {
        using var client = _factory.CreateClient();

        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Test Öğrenci",
            $"ogrenci_{Guid.NewGuid():N}@studypulse.test",
            "Pass1234!",
            UserRole.Student,
            ExamType.Yks,
            ScoreBranch.YksSay));

        registerResponse.EnsureSuccessStatusCode();
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth.AccessToken));
        Assert.StartsWith("SP-", auth.InviteCode);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var subjects = await client.GetFromJsonAsync<List<SubjectLookup>>("/api/curriculum/subjects?examType=Yks", JsonOptions);
        Assert.NotNull(subjects);
        Assert.NotEmpty(subjects);

        var tytMath = subjects.First();
        var mockResponse = await client.PostAsJsonAsync("/api/practice/mocks", new CreateMockExamRequest(
            ExamType.Yks,
            ScoreBranch.YksTyt,
            "3D Türkiye Geneli TYT",
            "3D Yayınları",
            DateOnly.FromDateTime(DateTime.UtcNow),
            165,
            "Süre yetişti",
            [new MockExamSubjectInput(tytMath.Id, 30, 4, 6)]));

        mockResponse.EnsureSuccessStatusCode();
        var mockDto = await mockResponse.Content.ReadFromJsonAsync<MockExamDto>(JsonOptions);
        Assert.NotNull(mockDto);
        Assert.Equal(29m, mockDto.TotalNet);
    }

    [Fact]
    public async Task AdminEndpoint_ShouldReturnForbidden_ForStudentRole()
    {
        using var client = _factory.CreateClient();
        var registerResponse = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Normal Öğrenci",
            $"student_{Guid.NewGuid():N}@studypulse.test",
            "Pass1234!",
            UserRole.Student,
            ExamType.Kpss,
            ScoreBranch.KpssGyGk));

        registerResponse.EnsureSuccessStatusCode();
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var adminRes = await client.GetAsync("/api/admin/overview");
        Assert.Equal(HttpStatusCode.Forbidden, adminRes.StatusCode);
    }

    [Fact]
    public async Task CoachAndParentLinkWorkflow_ShouldIsolateUnauthorizedStudents()
    {
        using var studentClient = _factory.CreateClient();
        using var coachClient = _factory.CreateClient();

        var studentReg = await studentClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Zeynep Aday",
            $"zeynep_{Guid.NewGuid():N}@studypulse.test",
            "Pass1234!",
            UserRole.Student,
            ExamType.Kpss,
            ScoreBranch.KpssEgitim));
        var studentAuth = await studentReg.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        var coachReg = await coachClient.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "Koç Selim",
            $"selim_{Guid.NewGuid():N}@studypulse.test",
            "Pass1234!",
            UserRole.Coach,
            null,
            null));
        var coachAuth = await coachReg.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        coachClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", coachAuth!.AccessToken);
        studentClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", studentAuth!.AccessToken);

        var linkRes = await coachClient.PostAsJsonAsync("/api/coaching/students/link", new LinkStudentRequest(studentAuth.InviteCode!));
        linkRes.EnsureSuccessStatusCode();

        // Pending iken ödev ataması reddedilmeli (403 Forbidden)
        var blockedAssign = await coachClient.PostAsJsonAsync("/api/coaching/assignments", new CreateAssignedTaskRequest(
            studentAuth.UserId, null, null, "Test Ödev", null, 20, 30, DateTime.UtcNow.AddDays(1)));
        Assert.Equal(HttpStatusCode.Forbidden, blockedAssign.StatusCode);

        // Öğrenci talebi kabul eder
        var pending = await studentClient.GetFromJsonAsync<List<PendingLinkRequestDto>>("/api/coaching/pending-links", JsonOptions);
        Assert.NotNull(pending);
        Assert.Single(pending);

        var acceptRes = await studentClient.PostAsync($"/api/coaching/pending-links/coach/{pending[0].LinkId}/respond?accept=true", null);
        acceptRes.EnsureSuccessStatusCode();

        // Artık ödev atanabilir
        var assignRes = await coachClient.PostAsJsonAsync("/api/coaching/assignments", new CreateAssignedTaskRequest(
            studentAuth.UserId, null, null, "KPSS Tarih Tekrarı", "Not çıkar", 30, 45, DateTime.UtcNow.AddDays(1)));
        assignRes.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task OpenApiAndSwagger_ShouldBeAccessible()
    {
        using var client = _factory.CreateClient();
        var openApiRes = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiRes.StatusCode);

        var swaggerRes = await client.GetAsync("/swagger/index.html");
        Assert.Equal(HttpStatusCode.OK, swaggerRes.StatusCode);
    }

    [Fact]
    public async Task SeededAdminAndDemoStudent_ShouldLoginSuccessfully()
    {
        using var client = _factory.CreateClient();

        var adminLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("admin@studypulse.test", "Admin123!"));
        adminLogin.EnsureSuccessStatusCode();
        var adminAuth = await adminLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.Equal(UserRole.Admin, adminAuth!.Role);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
        var adminOverview = await client.GetAsync("/api/admin/overview");
        Assert.Equal(HttpStatusCode.OK, adminOverview.StatusCode);

        var studentLogin = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("ogrenci@studypulse.test", "Ogrenci123!"));
        studentLogin.EnsureSuccessStatusCode();
        var studentAuth = await studentLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        Assert.Equal(UserRole.Student, studentAuth!.Role);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", studentAuth.AccessToken);
        var dashboard = await client.GetAsync("/api/analytics/dashboard");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
    }

    [Fact]
    public async Task RegisterEndpoint_ShouldReturnBadRequest_WhenDataAnnotationsFail()
    {
        using var client = _factory.CreateClient();
        var invalidRes = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "A",
            "gecersiz-eposta",
            "123",
            UserRole.Student,
            ExamType.Yks,
            ScoreBranch.YksSay));

        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);
    }

    private sealed record SubjectLookup(Guid Id, string Name);
}

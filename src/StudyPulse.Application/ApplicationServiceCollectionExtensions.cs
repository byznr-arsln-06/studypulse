using Microsoft.Extensions.DependencyInjection;
using StudyPulse.Application.Common.Helpers;
using StudyPulse.Application.Modules.Admin.Interfaces;
using StudyPulse.Application.Modules.Admin.Services;
using StudyPulse.Application.Modules.Analytics.Interfaces;
using StudyPulse.Application.Modules.Analytics.Services;
using StudyPulse.Application.Modules.Billing.Interfaces;
using StudyPulse.Application.Modules.Billing.Services;
using StudyPulse.Application.Modules.Coaching.Interfaces;
using StudyPulse.Application.Modules.Coaching.Services;
using StudyPulse.Application.Modules.Curriculum.Interfaces;
using StudyPulse.Application.Modules.Curriculum.Services;
using StudyPulse.Application.Modules.Flashcards.Interfaces;
using StudyPulse.Application.Modules.Flashcards.Services;
using StudyPulse.Application.Modules.Gamification.Interfaces;
using StudyPulse.Application.Modules.Gamification.Services;
using StudyPulse.Application.Modules.Identity.Interfaces;
using StudyPulse.Application.Modules.Identity.Services;
using StudyPulse.Application.Modules.Notes.Interfaces;
using StudyPulse.Application.Modules.Notes.Services;
using StudyPulse.Application.Modules.Notifications.Interfaces;
using StudyPulse.Application.Modules.Notifications.Services;
using StudyPulse.Application.Modules.Planner.Interfaces;
using StudyPulse.Application.Modules.Planner.Services;
using StudyPulse.Application.Modules.Practice.Interfaces;
using StudyPulse.Application.Modules.Practice.Services;
using StudyPulse.Application.Modules.Rooms.Interfaces;
using StudyPulse.Application.Modules.Rooms.Services;

namespace StudyPulse.Application;

public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddSingleton<INetCalculator, NetCalculator>();
        services.AddSingleton<ISpacedRepetitionAlgorithm, SpacedRepetitionAlgorithm>();

        services.AddScoped<IEntityAccessValidator, EntityAccessValidator>();
        services.AddScoped<IActivePlanResolver, ActivePlanResolver>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IQuotaChecker, QuotaChecker>();
        services.AddScoped<ICurriculumService, CurriculumService>();
        services.AddScoped<IPlannerService, PlannerService>();
        services.AddScoped<IStudySessionService, StudySessionService>();
        services.AddScoped<IStudyRoomService, StudyRoomService>();
        services.AddScoped<INoteService, NoteService>();
        services.AddScoped<IResourceService, ResourceService>();
        services.AddScoped<IFlashcardService, FlashcardService>();
        services.AddScoped<IPracticeService, PracticeService>();
        services.AddScoped<IMistakeLogService, MistakeLogService>();
        services.AddScoped<IAnalyticsService, AnalyticsService>();
        services.AddScoped<IGamificationService, GamificationService>();
        services.AddScoped<ISocialService, SocialService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ICoachingService, CoachingService>();
        services.AddScoped<IParentPortalService, ParentPortalService>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}

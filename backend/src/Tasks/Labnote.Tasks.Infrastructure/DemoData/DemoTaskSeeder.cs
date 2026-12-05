using Labnote.Tasks.Domain.Entities;
using Labnote.Tasks.Domain.Enums;
using Labnote.Tasks.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Labnote.Tasks.Infrastructure.DemoData;

/// <summary>
/// Gives the demo users their research tasks, for development. It only runs when the host asks for it,
/// and only fills an empty list: a demo user who already has tasks keeps exactly those.
/// </summary>
public static class DemoTaskSeeder
{
    // The demo users are created by the Auth API with these same ids: they must match DemoUserSeeder there.
    private static readonly Guid AdminDemoUserId = new("6f1d2c3a-8b47-4e59-9a10-5c2e7d8f0a01");
    private static readonly Guid UserDemoUserId = new("6f1d2c3a-8b47-4e59-9a10-5c2e7d8f0a02");

    // A study of how sleep restriction affects working memory. Due dates are counted in days from the day
    // the seed runs, so some tasks are always overdue and some always upcoming.
    private static readonly DemoTask[] AdminDemoTasks =
    [
        new("Review literature on sleep restriction and working memory",
            "Cover experimental studies from 2010 onwards. Note sample sizes, restriction protocols and the tasks used.",
            ResearchTaskCategory.LiteratureReview, ResearchTaskStatus.Completed, CreatedDaysAgo: 48, DueInDays: -30),
        new("Run power analysis for the main study",
            "Assume the effect size reported in the two latest meta-analyses and 80% power. Keep the script with the result.",
            ResearchTaskCategory.Analysis, ResearchTaskStatus.Completed, CreatedDaysAgo: 44, DueInDays: -26),
        new("Submit ethics amendment for overnight sessions",
            "The approved protocol only covers daytime testing. Attach the updated consent form and the night staffing plan.",
            ResearchTaskCategory.Documentation, ResearchTaskStatus.Completed, CreatedDaysAgo: 40, DueInDays: -21),
        new("Calibrate actigraphy wristbands",
            "Check all twelve devices against the reference unit and replace the batteries that drift.",
            ResearchTaskCategory.Experiment, ResearchTaskStatus.Completed, CreatedDaysAgo: 33, DueInDays: null),
        new("Run pilot session with five participants",
            "Full protocol, including the n-back task and the morning questionnaire. Time every step.",
            ResearchTaskCategory.Experiment, ResearchTaskStatus.Completed, CreatedDaysAgo: 30, DueInDays: -12),
        new("Recruit 40 participants for the main study",
            "Post on the department board and the student mailing list. 23 have signed up so far.",
            ResearchTaskCategory.DataCollection, ResearchTaskStatus.InProgress, CreatedDaysAgo: 27, DueInDays: -4),
        new("Clean and anonymise pilot data",
            "Remove names from the sleep diaries and replace participant numbers with random codes.",
            ResearchTaskCategory.Analysis, ResearchTaskStatus.Pending, CreatedDaysAgo: 22, DueInDays: -2),
        new("Book the sleep lab for the main study",
            "Four consecutive weeks are needed. Ask whether the second bedroom is available as well.",
            ResearchTaskCategory.Other, ResearchTaskStatus.Pending, CreatedDaysAgo: 19, DueInDays: 0),
        new("Pre-register the analysis plan",
            "State the hypotheses, the exclusion criteria and the model before any main data is collected.",
            ResearchTaskCategory.Documentation, ResearchTaskStatus.Pending, CreatedDaysAgo: 16, DueInDays: 2),
        new("Summarise meta-analyses of n-back performance",
            "One page comparing effect sizes for 1-back, 2-back and 3-back under sleep loss.",
            ResearchTaskCategory.LiteratureReview, ResearchTaskStatus.InProgress, CreatedDaysAgo: 13, DueInDays: 5),
        new("Collect baseline sleep diaries",
            "Seven nights per participant before their first lab session. Send a reminder on day three.",
            ResearchTaskCategory.DataCollection, ResearchTaskStatus.InProgress, CreatedDaysAgo: 10, DueInDays: 9),
        new("Draft the methods section",
            null,
            ResearchTaskCategory.Documentation, ResearchTaskStatus.InProgress, CreatedDaysAgo: 8, DueInDays: null),
        new("Run main experiment, cohort A",
            "Twenty participants, two nights each: one of normal sleep and one restricted to four hours.",
            ResearchTaskCategory.Experiment, ResearchTaskStatus.Pending, CreatedDaysAgo: 6, DueInDays: 21),
        new("Run main experiment, cohort B",
            "Same protocol as cohort A, with the order of the two nights reversed.",
            ResearchTaskCategory.Experiment, ResearchTaskStatus.Pending, CreatedDaysAgo: 5, DueInDays: 42),
        new("Fit mixed-effects model to reaction times",
            "Random intercepts per participant; compare against a model with random slopes for condition.",
            ResearchTaskCategory.Analysis, ResearchTaskStatus.Pending, CreatedDaysAgo: 2, DueInDays: 56),
    ];

    // A field comparison of low-cost air quality sensors against a reference station.
    private static readonly DemoTask[] UserDemoTasks =
    [
        new("Survey validation studies of low-cost PM2.5 sensors",
            "Focus on field studies that report humidity effects. Keep the summary table in the shared folder.",
            ResearchTaskCategory.LiteratureReview, ResearchTaskStatus.Completed, CreatedDaysAgo: 25, DueInDays: -10),
        new("Download reference station data for last month",
            "Hourly PM2.5, temperature and relative humidity from the city monitoring network.",
            ResearchTaskCategory.DataCollection, ResearchTaskStatus.Pending, CreatedDaysAgo: 12, DueInDays: -3),
        new("Co-locate six sensors with the reference station",
            "Mount them at inlet height and log at one-minute intervals for two weeks.",
            ResearchTaskCategory.Experiment, ResearchTaskStatus.InProgress, CreatedDaysAgo: 9, DueInDays: 6),
        new("Compare correction models for humidity bias",
            null,
            ResearchTaskCategory.Analysis, ResearchTaskStatus.Pending, CreatedDaysAgo: 4, DueInDays: null),
        new("Write the deployment protocol for field volunteers",
            "Step-by-step mounting instructions with photos, and what to do when a sensor stops reporting.",
            ResearchTaskCategory.Documentation, ResearchTaskStatus.Pending, CreatedDaysAgo: 1, DueInDays: 20),
    ];

    public static async Task SeedDemoTasksAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TasksDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DemoTaskSeeder));

        await SeedAsync(dbContext, logger, AdminDemoUserId, AdminDemoTasks, cancellationToken);
        await SeedAsync(dbContext, logger, UserDemoUserId, UserDemoTasks, cancellationToken);
    }

    private static async Task SeedAsync(
        TasksDbContext dbContext,
        ILogger logger,
        Guid userId,
        DemoTask[] demoTasks,
        CancellationToken cancellationToken)
    {
        if (!await dbContext.Set<UserReference>().AnyAsync(user => user.Id == userId, cancellationToken))
        {
            logger.LogWarning(
                "Demo user {UserId} does not exist, so their tasks were not seeded. "
                + "Start the Auth API with demo data enabled first, then start this API again",
                userId);
            return;
        }

        if (await dbContext.ResearchTasks.AnyAsync(task => task.UserId == userId, cancellationToken))
        {
            logger.LogInformation("Demo user {UserId} already has tasks; left unchanged", userId);
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var today = DateOnly.FromDateTime(DateTime.Today);

        foreach (var demoTask in demoTasks)
        {
            var task = ResearchTask.Create(
                Guid.NewGuid(),
                userId,
                demoTask.Title,
                demoTask.Description,
                demoTask.Category,
                demoTask.DueInDays is { } days ? today.AddDays(days) : null);

            if (demoTask.Status != ResearchTaskStatus.Pending)
            {
                task.ChangeStatus(demoTask.Status);
            }

            dbContext.ResearchTasks.Add(task);

            // A task is created "now" by design. The seed backdates each one so the list, which is ordered
            // by creation time, has a stable order and reads like a few weeks of work.
            dbContext.Entry(task).Property(seeded => seeded.CreatedAt).CurrentValue =
                now.AddDays(-demoTask.CreatedDaysAgo);
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Count} demo tasks for user {UserId}", demoTasks.Length, userId);
    }

    private sealed record DemoTask(
        string Title,
        string? Description,
        ResearchTaskCategory Category,
        ResearchTaskStatus Status,
        int CreatedDaysAgo,
        int? DueInDays);
}

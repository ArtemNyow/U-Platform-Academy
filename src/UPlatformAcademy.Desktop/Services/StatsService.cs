using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;

namespace UPlatformAcademy.Desktop.Services;

public sealed record UserStatsSummary(
    int TotalCategories,
    int TotalLessons,
    int CompletedLessons,
    double CompletionPercent,
    int CompletedQuizzes,
    int TotalQuizzes,
    double AverageQuizPercent,
    DateTime? LastActivityUtc);

public sealed class StatsService
{
    private readonly AppDbContext _db;

    public StatsService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<UserStatsSummary> GetUserStatsAsync(int userId, CancellationToken ct = default)
    {
        var totalCategories = await _db.Categories.CountAsync(ct);
        var totalLessons = await _db.Lessons.CountAsync(ct);
        var totalQuizzes = await _db.Quizzes.CountAsync(ct);

        var completedProgresses = await _db.LessonProgresses
            .AsNoTracking()
            .Where(lp => lp.UserId == userId && lp.IsCompleted)
            .ToListAsync(ct);

        var attempts = await _db.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .ToListAsync(ct);

        var completedLessons = completedProgresses.Count;
        var completionPercent = totalLessons == 0
            ? 0
            : Math.Round((double)completedLessons / totalLessons * 100, 1);

        var validAttempts = attempts.Where(a => a.TotalQuestions > 0).ToList();
        var averageQuizPercent = validAttempts.Count == 0
            ? 0
            : Math.Round(validAttempts.Average(a => (double)a.Score / a.TotalQuestions * 100), 1);

        var lastLessonDate = completedProgresses.Max(p => p.CompletedAt);
        var lastQuizDate = attempts.Count == 0 ? (DateTime?)null : attempts.Max(a => a.CompletedAt);
        var lastActivity = (lastLessonDate, lastQuizDate) switch
        {
            (null, null) => null,
            (not null, null) => lastLessonDate,
            (null, not null) => lastQuizDate,
            (DateTime l, DateTime q) => l >= q ? l : q
        };

        return new UserStatsSummary(
            TotalCategories: totalCategories,
            TotalLessons: totalLessons,
            CompletedLessons: completedLessons,
            CompletionPercent: completionPercent,
            CompletedQuizzes: attempts.Count,
            TotalQuizzes: totalQuizzes,
            AverageQuizPercent: averageQuizPercent,
            LastActivityUtc: lastActivity);
    }
}
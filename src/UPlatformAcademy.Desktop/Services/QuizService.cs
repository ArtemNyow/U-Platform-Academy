using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed record QuizSubmissionResult(
    QuizAttempt Attempt,
    int CorrectCount,
    int TotalQuestions,
    double Percentage,
    bool Passed);

public sealed class QuizService
{
    private readonly AppDbContext _db;

    public QuizService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Quiz>> GetQuizzesAsync(CancellationToken ct = default)
        => await _db.Quizzes
            .AsNoTracking()
            .Include(q => q.Category)
            .Include(q => q.Questions)
                .ThenInclude(q => q.Options)
            .OrderBy(q => q.Id)
            .ToListAsync(ct);

    public async Task<QuizSubmissionResult> SubmitAttemptAsync(
        int userId,
        int quizId,
        IReadOnlyDictionary<int, int> selectedOptionByQuestionId,
        double passThresholdPercent = 70.0,
        CancellationToken ct = default)
    {
        var quiz = await _db.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions)
                .ThenInclude(q => q.Options)
            .FirstOrDefaultAsync(q => q.Id == quizId, ct)
            ?? throw new InvalidOperationException("Тест не знайдено.");

        var totalQuestions = quiz.Questions.Count;
        var correctCount = 0;

        foreach (var question in quiz.Questions)
        {
            if (selectedOptionByQuestionId.TryGetValue(question.Id, out var optionId))
            {
                var option = question.Options.FirstOrDefault(o => o.Id == optionId);
                if (option is { IsCorrect: true })
                {
                    correctCount++;
                }
            }
        }

        var attempt = new QuizAttempt
        {
            UserId = userId,
            QuizId = quiz.Id,
            Score = correctCount,
            TotalQuestions = totalQuestions,
            CompletedAt = DateTime.UtcNow
        };

        _db.QuizAttempts.Add(attempt);
        await _db.SaveChangesAsync(ct);

        var percentage = totalQuestions == 0 ? 0 : Math.Round((double)correctCount / totalQuestions * 100, 1);
        var passed = percentage >= passThresholdPercent;

        return new QuizSubmissionResult(attempt, correctCount, totalQuestions, percentage, passed);
    }

    public async Task<List<QuizAttempt>> GetUserAttemptsAsync(int userId, CancellationToken ct = default)
        => await _db.QuizAttempts
            .AsNoTracking()
            .Include(a => a.Quiz)
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CompletedAt)
            .ToListAsync(ct);
}
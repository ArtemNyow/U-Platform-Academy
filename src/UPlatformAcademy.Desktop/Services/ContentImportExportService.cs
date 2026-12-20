using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed class ContentImportExportService
{
    private readonly AppDbContext _db;

    public ContentImportExportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task ExportToFileAsync(string filePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("Вкажіть шлях до JSON-файлу.");

        var categories = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Lessons)
            .Include(c => c.Quizzes)
                .ThenInclude(q => q.Questions)
                    .ThenInclude(q => q.Options)
            .OrderBy(c => c.SortOrder)
            .ToListAsync(ct);

        var document = new ContentDocument
        {
            Version = 1,
            ReplaceExisting = false,
            Categories = categories.Select(c => new CategoryDocument
            {
                Name = c.Name,
                Description = c.Description,
                Lessons = c.Lessons.OrderBy(l => l.Id).Select(l => new LessonDocument
                {
                    Title = l.Title,
                    Description = l.Description,
                    Content = l.Content
                }).ToList(),
                Quizzes = c.Quizzes.OrderBy(q => q.Id).Select(q => new QuizDocument
                {
                    Title = q.Title,
                    Description = q.Description,
                    Questions = q.Questions.OrderBy(question => question.Id).Select(question => new QuestionDocument
                    {
                        Text = question.Text,
                        Explanation = question.Explanation,
                        Options = question.Options.OrderBy(option => option.Id).Select(option => new AnswerOptionDocument
                        {
                            Text = option.Text,
                            IsCorrect = option.IsCorrect
                        }).ToList()
                    }).ToList()
                }).ToList()
            }).ToList()
        };

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
            Directory.CreateDirectory(directory);

        var json = JsonSerializer.Serialize(document, CreateJsonOptions());
        await File.WriteAllTextAsync(filePath, json, ct);
    }

    public async Task<ContentImportResult> ImportFromFileAsync(string filePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            throw new FileNotFoundException("JSON-файл не знайдено.", filePath);

        var json = await File.ReadAllTextAsync(filePath, ct);
        var document = JsonSerializer.Deserialize<ContentDocument>(json, CreateJsonOptions())
            ?? throw new InvalidDataException("Файл не містить очікуваної структури U-Platform Academy.");

        if (document.Categories is null || document.Categories.Count == 0)
            throw new InvalidDataException("У файлі немає розділів для імпорту.");

        if (document.ReplaceExisting)
        {
            _db.LessonProgresses.RemoveRange(_db.LessonProgresses);
            _db.QuizAttempts.RemoveRange(_db.QuizAttempts);
            _db.AnswerOptions.RemoveRange(_db.AnswerOptions);
            _db.Questions.RemoveRange(_db.Questions);
            _db.Quizzes.RemoveRange(_db.Quizzes);
            _db.Lessons.RemoveRange(_db.Lessons);
            _db.Categories.RemoveRange(_db.Categories);
            await _db.SaveChangesAsync(ct);
        }

        var importedCategories = 0;
        var importedLessons = 0;
        var importedQuizzes = 0;

        foreach (var categoryDocument in document.Categories)
        {
            if (string.IsNullOrWhiteSpace(categoryDocument.Name))
                continue;

            var category = await _db.Categories
                .Include(c => c.Lessons)
                .Include(c => c.Quizzes)
                    .ThenInclude(q => q.Questions)
                        .ThenInclude(question => question.Options)
                .FirstOrDefaultAsync(c => c.Name.ToLower() == categoryDocument.Name.Trim().ToLower(), ct);

            if (category is null)
            {
                var maxOrder = await _db.Categories.MaxAsync(c => (int?)c.SortOrder, ct) ?? 0;
                category = new Category
                {
                    Name = categoryDocument.Name.Trim(),
                    Description = categoryDocument.Description?.Trim() ?? string.Empty,
                    SortOrder = maxOrder + 1
                };
                _db.Categories.Add(category);
                importedCategories++;
            }
            else
            {
                category.Description = categoryDocument.Description?.Trim() ?? category.Description;
            }

            foreach (var lessonDocument in categoryDocument.Lessons ?? [])
            {
                if (string.IsNullOrWhiteSpace(lessonDocument.Title))
                    continue;

                var lesson = await _db.Lessons
                    .FirstOrDefaultAsync(l => l.CategoryId == category.Id && l.Title.ToLower() == lessonDocument.Title.Trim().ToLower(), ct);

                if (lesson is null)
                {
                    lesson = new Lesson
                    {
                        Category = category,
                        Title = lessonDocument.Title.Trim(),
                        Description = lessonDocument.Description?.Trim() ?? string.Empty,
                        Content = lessonDocument.Content?.Trim() ?? string.Empty,
                        CreatedAt = DateTime.UtcNow
                    };
                    _db.Lessons.Add(lesson);
                    importedLessons++;
                }
                else
                {
                    lesson.Description = lessonDocument.Description?.Trim() ?? lesson.Description;
                    lesson.Content = lessonDocument.Content?.Trim() ?? lesson.Content;
                }
            }

            foreach (var quizDocument in categoryDocument.Quizzes ?? [])
            {
                if (string.IsNullOrWhiteSpace(quizDocument.Title))
                    continue;

                var quiz = await _db.Quizzes
                    .Include(q => q.Questions)
                        .ThenInclude(question => question.Options)
                    .FirstOrDefaultAsync(q => q.CategoryId == category.Id && q.Title.ToLower() == quizDocument.Title.Trim().ToLower(), ct);

                if (quiz is null)
                {
                    quiz = new Quiz
                    {
                        Category = category,
                        Title = quizDocument.Title.Trim(),
                        Description = quizDocument.Description?.Trim() ?? string.Empty
                    };
                    _db.Quizzes.Add(quiz);
                    importedQuizzes++;
                }
                else
                {
                    quiz.Description = quizDocument.Description?.Trim() ?? quiz.Description;
                    _db.AnswerOptions.RemoveRange(quiz.Questions.SelectMany(q => q.Options));
                    _db.Questions.RemoveRange(quiz.Questions);
                    quiz.Questions.Clear();
                }

                foreach (var questionDocument in quizDocument.Questions ?? [])
                {
                    if (string.IsNullOrWhiteSpace(questionDocument.Text))
                        continue;

                    var question = new Question
                    {
                        Text = questionDocument.Text.Trim(),
                        Explanation = questionDocument.Explanation?.Trim() ?? string.Empty
                    };

                    foreach (var optionDocument in questionDocument.Options ?? [])
                    {
                        if (string.IsNullOrWhiteSpace(optionDocument.Text))
                            continue;

                        question.Options.Add(new AnswerOption
                        {
                            Text = optionDocument.Text.Trim(),
                            IsCorrect = optionDocument.IsCorrect
                        });
                    }

                    quiz.Questions.Add(question);
                }
            }
        }

        await _db.SaveChangesAsync(ct);
        return new ContentImportResult(importedCategories, importedLessons, importedQuizzes);
    }

    private static JsonSerializerOptions CreateJsonOptions() => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };
}

public sealed record ContentImportResult(int Categories, int Lessons, int Quizzes);

public sealed class ContentDocument
{
    public int Version { get; set; } = 1;
    public bool ReplaceExisting { get; set; }
    public List<CategoryDocument> Categories { get; set; } = [];
}

public sealed class CategoryDocument
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<LessonDocument> Lessons { get; set; } = [];
    public List<QuizDocument> Quizzes { get; set; } = [];
}

public sealed class LessonDocument
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public sealed class QuizDocument
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<QuestionDocument> Questions { get; set; } = [];
}

public sealed class QuestionDocument
{
    public string Text { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public List<AnswerOptionDocument> Options { get; set; } = [];
}

public sealed class AnswerOptionDocument
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

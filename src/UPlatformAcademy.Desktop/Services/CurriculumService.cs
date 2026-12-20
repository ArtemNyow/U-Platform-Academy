using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed class CurriculumService
{
    private readonly AppDbContext _db;

    public CurriculumService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default)
        => await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.SortOrder)
            .ThenBy(c => c.Name)
            .Include(c => c.Lessons)
            .ToListAsync(ct);

    public async Task<List<Lesson>> GetLessonsByCategoryAsync(int categoryId, CancellationToken ct = default)
        => await _db.Lessons
            .AsNoTracking()
            .Where(l => l.CategoryId == categoryId)
            .OrderBy(l => l.Id)
            .ToListAsync(ct);

    public async Task<HashSet<int>> GetCompletedLessonIdsAsync(int userId, CancellationToken ct = default)
    {
        var ids = await _db.LessonProgresses
            .AsNoTracking()
            .Where(lp => lp.UserId == userId && lp.IsCompleted)
            .Select(lp => lp.LessonId)
            .ToListAsync(ct);

        return ids.ToHashSet();
    }

    public async Task SetLessonCompletedAsync(int userId, int lessonId, bool isCompleted, CancellationToken ct = default)
    {
        var progress = await _db.LessonProgresses
            .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == lessonId, ct);

        if (progress is null)
        {
            progress = new LessonProgress
            {
                UserId = userId,
                LessonId = lessonId,
                IsCompleted = isCompleted,
                CompletedAt = isCompleted ? DateTime.UtcNow : null
            };
            _db.LessonProgresses.Add(progress);
        }
        else
        {
            progress.IsCompleted = isCompleted;
            progress.CompletedAt = isCompleted ? DateTime.UtcNow : null;
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task<Category> CreateCategoryAsync(string name, string description, CancellationToken ct = default)
    {
        var maxOrder = await _db.Categories.MaxAsync(c => (int?)c.SortOrder, ct) ?? 0;
        var category = new Category
        {
            Name = name.Trim(),
            Description = description.Trim(),
            SortOrder = maxOrder + 1
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);
        return category;
    }

    public async Task UpdateCategoryAsync(int id, string name, string description, CancellationToken ct = default)
    {
        var category = await _db.Categories.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Розділ не знайдено.");

        category.Name = name.Trim();
        category.Description = description.Trim();
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteCategoryAsync(int id, CancellationToken ct = default)
    {
        var category = await _db.Categories.FindAsync([id], ct);
        if (category is null) return;

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Lesson> CreateLessonAsync(
        int categoryId,
        string title,
        string description,
        string content,
        CancellationToken ct = default)
    {
        var lesson = new Lesson
        {
            CategoryId = categoryId,
            Title = title.Trim(),
            Description = description.Trim(),
            Content = content.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Lessons.Add(lesson);
        await _db.SaveChangesAsync(ct);
        return lesson;
    }

    public async Task UpdateLessonAsync(
        int id,
        int categoryId,
        string title,
        string description,
        string content,
        CancellationToken ct = default)
    {
        var lesson = await _db.Lessons.FindAsync([id], ct)
            ?? throw new InvalidOperationException("Урок не знайдено.");

        lesson.CategoryId = categoryId;
        lesson.Title = title.Trim();
        lesson.Description = description.Trim();
        lesson.Content = content.Trim();
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteLessonAsync(int id, CancellationToken ct = default)
    {
        var lesson = await _db.Lessons.FindAsync([id], ct);
        if (lesson is null) return;

        _db.Lessons.Remove(lesson);
        await _db.SaveChangesAsync(ct);
    }
}
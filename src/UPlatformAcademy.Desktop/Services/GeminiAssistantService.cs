using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Data;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Services;

public sealed record GeminiCallResult(bool Success, string ReplyText);

public sealed class GeminiAssistantService
{
    private const string DefaultModelName = "gemini-2.5-flash-lite";

    private readonly AppDbContext _db;
    private readonly GeminiSettingsService _settings;

    public GeminiAssistantService(AppDbContext db, GeminiSettingsService settings)
    {
        _db = db;
        _settings = settings;
    }

    public Task<GeminiCallResult> TestConnectionAsync() =>
        SendPromptAsync("Перевірка зв'язку. Відповідай коротко українською.");

    public async Task<List<ChatMessage>> GetHistoryAsync(int userId, int limit = 50)
    {
        return await _db.ChatMessages
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();
    }

    public async Task<GeminiCallResult> AskAsync(int userId, string prompt)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            return new GeminiCallResult(false, "Введіть запитання.");

        var cleanPrompt = prompt.Trim();

        _db.ChatMessages.Add(new ChatMessage
        {
            UserId = userId,
            Message = cleanPrompt,
            IsFromAssistant = false,
            CreatedAt = DateTime.UtcNow
        });

        var contextBlock = await BuildRelevantLessonsContextAsync(cleanPrompt);
        var systemInstruction =
            "Ти — навчальний AI-асистент платформи U-Platform Academy ('Основи інженерії безпілотних платформ'). " +
            "Відповідай українською, просто і зрозуміло. " +
            "Насамперед спирайся на надані навчальні матеріали з бази даних. " +
            "Не вигадуй фактів, яких немає в матеріалах. " +
            "Якщо відповіді немає в наданих уроках, чесно скажи про це. " +
            "За можливості вказуй назву уроку, на якому ґрунтується відповідь.";

        var fullPrompt = string.IsNullOrWhiteSpace(contextBlock)
            ? $"Контекст з бази уроків: відсутній.\n\nЗапитання користувача: {cleanPrompt}"
            : $"{contextBlock}\n\nЗапитання користувача: {cleanPrompt}";

        var result = await SendPromptAsync(fullPrompt, systemInstruction);

        _db.ChatMessages.Add(new ChatMessage
        {
            UserId = userId,
            Message = result.ReplyText,
            IsFromAssistant = true,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();
        return result;
    }

    private async Task<string> BuildRelevantLessonsContextAsync(string prompt)
    {
        var keywords = prompt
            .ToLowerInvariant()
            .Split([' ', ',', '.', '?', '!', ':', ';', '\n', '\r', '\t', '(', ')', '"', '\''],
                StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3)
            .Distinct()
            .Take(8)
            .ToArray();

        var lessons = await _db.Lessons
            .AsNoTracking()
            .Include(l => l.Category)
            .Take(100)
            .ToListAsync();

        if (lessons.Count == 0)
            return string.Empty;

        var ranked = lessons
            .Select(l =>
            {
                var hay = $"{l.Category?.Name} {l.Title} {l.Description} {l.Content}".ToLowerInvariant();
                var score = keywords.Count(k => hay.Contains(k));
                return (Lesson: l, Score: score);
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(3)
            .Select(x => x.Lesson)
            .ToList();

        if (ranked.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        sb.AppendLine("Релевантні матеріали з бази даних:");

        foreach (var lesson in ranked)
        {
            var snippet = (lesson.Content ?? string.Empty).Trim();
            if (snippet.Length > 900)
                snippet = snippet[..900] + "...";

            sb.AppendLine($"--- Урок: \"{lesson.Title}\" (Розділ: {lesson.Category?.Name ?? "Без розділу"}) ---");
            if (!string.IsNullOrWhiteSpace(lesson.Description))
                sb.AppendLine($"Опис: {lesson.Description.Trim()}");
            sb.AppendLine(snippet);
        }

        return sb.ToString();
    }

    private async Task<GeminiCallResult> SendPromptAsync(string prompt, string? systemInstruction = null)
    {
        var apiKey = _settings.CurrentApiKey?.Trim();
        if (!GeminiSettingsService.IsValidKeyFormat(apiKey))
            return new GeminiCallResult(false, "Некоректний формат API-ключа. Введіть повний ключ без пробілів.");

        var model = string.IsNullOrWhiteSpace(_settings.ModelName)
            ? DefaultModelName
            : _settings.ModelName.Trim();

        try
        {
            using var client = new Client(apiKey: apiKey);
            var config = new GenerateContentConfig();

            if (!string.IsNullOrWhiteSpace(systemInstruction))
            {
                config.SystemInstruction = new Content
                {
                    Parts = [new Part { Text = systemInstruction }]
                };
            }

            var response = await client.Models.GenerateContentAsync(model, prompt, config, default);
            var text = response.Text?.Trim();
            return new GeminiCallResult(
                true,
                string.IsNullOrWhiteSpace(text) ? "Gemini повернув порожню відповідь." : text);
        }
        catch (TaskCanceledException)
        {
            return new GeminiCallResult(false, "Час очікування відповіді від Gemini вичерпано.");
        }
        catch (Google.GenAI.ClientError ex)
        {
            var message = ex.StatusCode switch
            {
                400 => "API-ключ недійсний або запит сформовано некоректно.",
                401 or 403 => "API-ключ недійсний або не має доступу до Gemini API.",
                429 => "Перевищено ліміт запитів до Gemini API.",
                404 => "Вибрана модель Gemini недоступна.",
                _ => "Gemini відхилив запит."
            };
            return new GeminiCallResult(false, message);
        }
        catch (HttpRequestException)
        {
            return new GeminiCallResult(false, "Немає з'єднання з сервісом Gemini.");
        }
        catch (Exception ex)
        {
            return new GeminiCallResult(false, $"Не вдалося отримати відповідь Gemini: {ex.Message}");
        }
    }
}
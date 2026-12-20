using System;
using System.Collections.Generic;

namespace UPlatformAcademy.Desktop.Models;

public enum UserRole
{
    User = 0,
    Admin = 1
}

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<LessonProgress> LessonProgresses { get; set; } = [];
    public List<QuizAttempt> QuizAttempts { get; set; } = [];
    public List<ChatMessage> ChatMessages { get; set; } = [];
}

public sealed class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int SortOrder { get; set; }

    public List<Lesson> Lessons { get; set; } = [];
    public List<Quiz> Quizzes { get; set; } = [];
}

public sealed class Lesson
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Category? Category { get; set; }
    public List<LessonProgress> Progresses { get; set; } = [];
}

public sealed class LessonProgress
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int LessonId { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }

    public User? User { get; set; }
    public Lesson? Lesson { get; set; }
}

public sealed class Quiz
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public Category? Category { get; set; }
    public List<Question> Questions { get; set; } = [];
    public List<QuizAttempt> Attempts { get; set; } = [];
}

public sealed class Question
{
    public int Id { get; set; }
    public int QuizId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;

    public Quiz? Quiz { get; set; }
    public List<AnswerOption> Options { get; set; } = [];
}

public sealed class AnswerOption
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }

    public Question? Question { get; set; }
}

public sealed class QuizAttempt
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int QuizId { get; set; }
    public int Score { get; set; }
    public int TotalQuestions { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
    public Quiz? Quiz { get; set; }
}

public sealed class ChatMessage
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsFromAssistant { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
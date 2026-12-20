using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using UPlatformAcademy.Desktop.Models;
using UPlatformAcademy.Desktop.Services;

namespace UPlatformAcademy.Desktop.ViewModels;

public sealed class NavItem
{
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public bool AdminOnly { get; init; }
}

public sealed class QuizQuestionView : ViewModelBase
{
    private AnswerOption? _selectedOption;
    private readonly Action<int, int> _selectAnswer;

    public QuizQuestionView(Question question, Action<int, int> selectAnswer, int questionNumber = 1)
    {
        Question = question;
        _selectAnswer = selectAnswer;
        QuestionNumber = questionNumber;
    }

    public Question Question { get; }
    public ObservableCollection<AnswerOption> Options { get; } = new();

    public AnswerOption? SelectedOption
    {
        get => _selectedOption;
        set
        {
            if (SetProperty(ref _selectedOption, value) && value is not null)
                _selectAnswer(Question.Id, value.Id);
        }
    }

    public int QuestionNumber { get; }
}

public sealed class MainViewModel : ViewModelBase
{
    private const string DefaultGeminiModel = "gemini-2.5-flash-lite";

    private readonly SessionService _session;
    private readonly GeminiSettingsService _geminiSettings;

    private string _currentSection = "Home";
    private bool _isFirstRun;
    private bool _isAuthenticated;
    private bool _isAdmin;
    private string _currentUserLabel = "Гість";
    private string _statusMessage = "Готово";

    // Auth / FirstRunAdmin
    private string _authUsername = string.Empty;
    private string _authEmail = string.Empty;
    private string _authPassword = string.Empty;
    private bool _isRegisterMode;

    // Curriculum
    private Category? _selectedCategory;
    private Lesson? _selectedLesson;
    private bool _isSelectedLessonCompleted;

    // Quizzes
    private Quiz? _selectedQuiz;
    private string _lastQuizSummary = "Тест ще не пройдено.";

    // Profile
    private string _profileName = "Гість";
    private string _profileEmail = "Email не вказано";
    private string _profileRole = "Користувач";
    private string _profileCreatedAt = "—";

    // Stats
    private string _statsSummary = "Увійдіть, щоб побачити статистику.";
    private int _totalCategories;
    private int _totalLessons;
    private int _completedLessons;
    private double _completionPercent;
    private int _completedQuizzes;
    private double _averageQuizPercent;
    private string _lastActivity = "Поки немає активності";

    // Admin CRUD
    private string _newCategoryName = string.Empty;
    private string _newCategoryDescription = string.Empty;
    private string _newLessonTitle = string.Empty;
    private string _newLessonDescription = string.Empty;
    private string _newLessonContent = string.Empty;
    private string _editCategoryName = string.Empty;
    private string _editCategoryDescription = string.Empty;
    private string _editLessonTitle = string.Empty;
    private string _editLessonDescription = string.Empty;
    private string _editLessonContent = string.Empty;
    private string _contentJsonPath = "UPlatformAcademy-content.json";
    private string _contentImportExportStatus = "JSON-файл можна експортувати або імпортувати в адмінці.";

    // Gemini AI
    private string _geminiApiKeyInput = string.Empty;
    private string _geminiModelInput = DefaultGeminiModel;
    private string _aiPrompt = string.Empty;
    private string _aiReply = "Введіть запитання або перевірте підключення до Gemini API.";

    private bool _isLessonCatalogVisible = true;
    private bool _isLessonReaderVisible;
    private bool _isQuizCatalogVisible = true;
    private bool _isQuizPlayerVisible;
    private int _answeredQuizCount;

    public ObservableCollection<NavItem> NavItems { get; } =
    [
        new() { Key = "Home", Title = "Головна" },
        new() { Key = "Learn", Title = "Навчання" },
        new() { Key = "Quizzes", Title = "Тестування" },
        new() { Key = "Assistant", Title = "AI-асистент" },
        new() { Key = "Profile", Title = "Мій кабінет" },
        new() { Key = "Admin", Title = "Керування матеріалами", AdminOnly = true }
    ];

    public ObservableCollection<Category> Categories { get; } = [];
    public ObservableCollection<Lesson> Lessons { get; } = [];
    public ObservableCollection<Quiz> Quizzes { get; } = [];
    public ObservableCollection<QuizQuestionView> CurrentQuizQuestions { get; } = [];
    public ObservableCollection<string> ChatHistory { get; } = [];
    public Dictionary<int, int> SelectedQuizAnswers { get; } = [];

    private int _totalQuizzes;
    private bool _hasQuizAttempts;

    public MainViewModel()
    {
        _session = App.Services.GetRequiredService<SessionService>();
        _geminiSettings = App.Services.GetRequiredService<GeminiSettingsService>();
        _geminiModelInput = string.IsNullOrWhiteSpace(_geminiSettings.ModelName)
            ? DefaultGeminiModel
            : _geminiSettings.ModelName;

        _session.SessionChanged += OnSessionChanged;
        OnSessionChanged();
        _ = InitializeAsync();
    }

    public string CurrentSection
    {
        get => _currentSection;
        set
        {
            if (SetProperty(ref _currentSection, value))
            {
                OnPropertyChanged(nameof(IsFirstRunSection));
                OnPropertyChanged(nameof(IsAuthSection));
                OnPropertyChanged(nameof(IsHomeSection));
                OnPropertyChanged(nameof(IsLearnSection));
                OnPropertyChanged(nameof(IsQuizzesSection));
                OnPropertyChanged(nameof(IsAssistantSection));
                OnPropertyChanged(nameof(IsStatsSection));
                OnPropertyChanged(nameof(IsProfileSection));
                OnPropertyChanged(nameof(IsAdminSection));
            }
        }
    }

    public bool IsFirstRunSection => CurrentSection == "FirstRunAdmin";
    public bool IsAuthSection => CurrentSection == "Auth";
    public bool IsHomeSection => CurrentSection == "Home";
    public bool IsLearnSection => CurrentSection == "Learn";
    public bool IsQuizzesSection => CurrentSection == "Quizzes";
    public bool IsAssistantSection => CurrentSection == "Assistant";
    public bool IsStatsSection => CurrentSection == "Stats";
    public bool IsProfileSection => CurrentSection == "Profile";
    public bool IsAdminSection => CurrentSection == "Admin";

    public bool IsFirstRun { get => _isFirstRun; set => SetProperty(ref _isFirstRun, value); }
    public bool IsAuthenticated { get => _isAuthenticated; set => SetProperty(ref _isAuthenticated, value); }
    public bool IsAdmin { get => _isAdmin; set => SetProperty(ref _isAdmin, value); }
    public string CurrentUserLabel { get => _currentUserLabel; set => SetProperty(ref _currentUserLabel, value); }
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

    public string AuthUsername { get => _authUsername; set => SetProperty(ref _authUsername, value); }
    public string AuthEmail { get => _authEmail; set => SetProperty(ref _authEmail, value); }
    public string AuthPassword { get => _authPassword; set => SetProperty(ref _authPassword, value); }
    public bool IsRegisterMode { get => _isRegisterMode; set => SetProperty(ref _isRegisterMode, value); }

    public Category? SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                EditCategoryName = value?.Name ?? string.Empty;
                EditCategoryDescription = value?.Description ?? string.Empty;
                _ = LoadLessonsForSelectedCategoryAsync();
            }
        }
    }

    public Lesson? SelectedLesson
    {
        get => _selectedLesson;
        set
        {
            if (SetProperty(ref _selectedLesson, value))
            {
                EditLessonTitle = value?.Title ?? string.Empty;
                EditLessonDescription = value?.Description ?? string.Empty;
                EditLessonContent = value?.Content ?? string.Empty;
                _ = RefreshSelectedLessonCompletionAsync();
            }
        }
    }

    public bool IsSelectedLessonCompleted
    {
        get => _isSelectedLessonCompleted;
        set => SetProperty(ref _isSelectedLessonCompleted, value);
    }

    public Quiz? SelectedQuiz
    {
        get => _selectedQuiz;
        set
        {
            if (SetProperty(ref _selectedQuiz, value))
            {
                SelectedQuizAnswers.Clear();
                CurrentQuizQuestions.Clear();
                AnsweredQuizCount = 0;
                LastQuizSummary = "Тест ще не пройдено.";
                if (value is null) return;

                var questionNumber = 1;
                foreach (var question in value.Questions)
                {
                    var presentation = new QuizQuestionView(question, SelectQuizAnswer, questionNumber++);
                    foreach (var option in question.Options)
                        presentation.Options.Add(option);
                    CurrentQuizQuestions.Add(presentation);
                }
            }
        }
    }

    public string LastQuizSummary { get => _lastQuizSummary; set => SetProperty(ref _lastQuizSummary, value); }
    public string StatsSummary { get => _statsSummary; set => SetProperty(ref _statsSummary, value); }
    public int TotalCategories { get => _totalCategories; set => SetProperty(ref _totalCategories, value); }
    public int TotalLessons { get => _totalLessons; set => SetProperty(ref _totalLessons, value); }
    public int CompletedLessons { get => _completedLessons; set => SetProperty(ref _completedLessons, value); }
    public double CompletionPercent { get => _completionPercent; set => SetProperty(ref _completionPercent, value); }
    public int CompletedQuizzes { get => _completedQuizzes; set => SetProperty(ref _completedQuizzes, value); }
    public int TotalQuizzes { get => _totalQuizzes; set => SetProperty(ref _totalQuizzes, value); }
    public double AverageQuizPercent { get => _averageQuizPercent; set => SetProperty(ref _averageQuizPercent, value); }
    public string LastActivity { get => _lastActivity; set => SetProperty(ref _lastActivity, value); }

    public string ProfileName { get => _profileName; set => SetProperty(ref _profileName, value); }
    public string ProfileEmail { get => _profileEmail; set => SetProperty(ref _profileEmail, value); }
    public string ProfileRole { get => _profileRole; set => SetProperty(ref _profileRole, value); }
    public string ProfileCreatedAt { get => _profileCreatedAt; set => SetProperty(ref _profileCreatedAt, value); }

    public string NewCategoryName { get => _newCategoryName; set => SetProperty(ref _newCategoryName, value); }
    public string NewCategoryDescription { get => _newCategoryDescription; set => SetProperty(ref _newCategoryDescription, value); }
    public string NewLessonTitle { get => _newLessonTitle; set => SetProperty(ref _newLessonTitle, value); }
    public string NewLessonDescription { get => _newLessonDescription; set => SetProperty(ref _newLessonDescription, value); }
    public string NewLessonContent { get => _newLessonContent; set => SetProperty(ref _newLessonContent, value); }
    public string EditCategoryName { get => _editCategoryName; set => SetProperty(ref _editCategoryName, value); }
    public string EditCategoryDescription { get => _editCategoryDescription; set => SetProperty(ref _editCategoryDescription, value); }
    public string EditLessonTitle { get => _editLessonTitle; set => SetProperty(ref _editLessonTitle, value); }
    public string EditLessonDescription { get => _editLessonDescription; set => SetProperty(ref _editLessonDescription, value); }
    public string EditLessonContent { get => _editLessonContent; set => SetProperty(ref _editLessonContent, value); }
    public string ContentJsonPath { get => _contentJsonPath; set => SetProperty(ref _contentJsonPath, value); }
    public string ContentImportExportStatus { get => _contentImportExportStatus; set => SetProperty(ref _contentImportExportStatus, value); }

    public string GeminiApiKeyInput { get => _geminiApiKeyInput; set => SetProperty(ref _geminiApiKeyInput, value); }
    public string GeminiModelInput { get => _geminiModelInput; set => SetProperty(ref _geminiModelInput, value); }
    public string AiPrompt { get => _aiPrompt; set => SetProperty(ref _aiPrompt, value); }
    public string AiReply { get => _aiReply; set => SetProperty(ref _aiReply, value); }

    public ObservableCollection<QuizAttempt> QuizAttempts { get; } = [];

    public bool HasQuizAttempts { get => _hasQuizAttempts; set => SetProperty(ref _hasQuizAttempts, value); }

    public bool IsLessonCatalogVisible
    {
        get => _isLessonCatalogVisible;
        set => SetProperty(ref _isLessonCatalogVisible, value);
    }

    public bool IsLessonReaderVisible
    {
        get => _isLessonReaderVisible;
        set => SetProperty(ref _isLessonReaderVisible, value);
    }

    public bool IsQuizCatalogVisible
    {
        get => _isQuizCatalogVisible;
        set => SetProperty(ref _isQuizCatalogVisible, value);
    }

    public bool IsQuizPlayerVisible
    {
        get => _isQuizPlayerVisible;
        set => SetProperty(ref _isQuizPlayerVisible, value);
    }

    public int AnsweredQuizCount
    {
        get => _answeredQuizCount;
        set => SetProperty(ref _answeredQuizCount, value);
    }

    public void SelectQuizAnswer(int questionId, int optionId)
    {
        SelectedQuizAnswers[questionId] = optionId;
        AnsweredQuizCount = SelectedQuizAnswers.Count;
    }

    public async Task InitializeAsync()
    {
        try
        {
            using var scope = App.Services.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
            var hasUsers = await auth.HasAnyUserAsync();

            IsFirstRun = !hasUsers;
            CurrentSection = IsFirstRun ? "FirstRunAdmin" : "Auth";
            StatusMessage = IsFirstRun
                ? "Перший запуск: створіть обліковий запис адміністратора"
                : "Увійдіть або зареєструйтесь для збереження прогресу";

            await LoadCurriculumAndQuizzesAsync();
        }
        catch (Exception ex)
        {
            StatusMessage = $"Помилка ініціалізації: {ex.Message}";
        }
    }

    public void Navigate(string? sectionKey)
    {
        if (string.IsNullOrWhiteSpace(sectionKey)) return;

        if (!_session.IsAuthenticated && sectionKey is "Learn" or "Quizzes" or "Assistant" or "Stats" or "Profile" or "Admin")
        {
            CurrentSection = "Auth";
            StatusMessage = "Спочатку увійдіть або зареєструйтесь.";
            return;
        }

        if (sectionKey == "Admin" && !IsAdmin)
        {
            StatusMessage = "Розділ доступний лише адміністратору.";
            return;
        }

        CurrentSection = sectionKey;
        if (sectionKey == "Learn")
        {
            IsLessonCatalogVisible = true;
            IsLessonReaderVisible = false;
        }
        if (sectionKey == "Quizzes")
        {
            IsQuizCatalogVisible = true;
            IsQuizPlayerVisible = false;
        }
        if (sectionKey == "Stats") _ = LoadStatsAsync();
        if (sectionKey == "Profile") _ = LoadStatsAsync();
        if (sectionKey == "Assistant") _ = LoadChatHistoryAsync();
    }

    public void ToggleAuthMode() => IsRegisterMode = !IsRegisterMode;

    public async Task CreateInitialAdminAsync()
    {
        using var scope = App.Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();
        var res = await auth.CreateInitialAdminAsync(AuthUsername, AuthEmail, AuthPassword);
        StatusMessage = res.Message;

        if (res.Success && res.User is not null)
        {
            IsFirstRun = false;
            AuthPassword = string.Empty;
            _session.SetCurrentUser(res.User);
            CurrentSection = "Home";
            await LoadChatHistoryAsync();
            await LoadStatsAsync();
        }
    }

    public async Task SubmitAuthAsync()
    {
        using var scope = App.Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<AuthService>();

        var res = IsRegisterMode
            ? await auth.RegisterAsync(AuthUsername, AuthEmail, AuthPassword)
            : await auth.LoginAsync(AuthUsername, AuthPassword);

        StatusMessage = res.Message;
        if (res.Success && res.User is not null)
        {
            AuthPassword = string.Empty;
            _session.SetCurrentUser(res.User);
            CurrentSection = "Home";
            await LoadChatHistoryAsync();
            await LoadStatsAsync();
        }
    }

    public void SignOut()
    {
        _session.SignOut();
        ChatHistory.Clear();
        SelectedQuizAnswers.Clear();
        CurrentSection = IsFirstRun ? "FirstRunAdmin" : "Auth";
        StatusMessage = "Ви вийшли з облікового запису.";
    }

    public async Task ToggleLessonCompletedAsync()
    {
        if (_session.CurrentUser is null || SelectedLesson is null)
        {
            StatusMessage = "Увійдіть і оберіть урок.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        var nextState = !IsSelectedLessonCompleted;
        await curriculum.SetLessonCompletedAsync(_session.CurrentUser.Id, SelectedLesson.Id, nextState);
        IsSelectedLessonCompleted = nextState;
        StatusMessage = nextState ? "Урок позначено як завершений." : "Відмітку завершення знято.";
        await LoadStatsAsync();
    }

    public async Task CreateLessonInAdminAsync()
    {
        if (!IsAdmin || SelectedCategory is null || string.IsNullOrWhiteSpace(NewLessonTitle))
        {
            StatusMessage = "Оберіть тему та введіть назву уроку.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.CreateLessonAsync(SelectedCategory.Id, NewLessonTitle, NewLessonDescription, NewLessonContent);

        NewLessonTitle = string.Empty;
        NewLessonDescription = string.Empty;
        NewLessonContent = string.Empty;
        StatusMessage = "Урок додано до бази SQLite.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task SubmitSimpleQuizAsync()
    {
        if (_session.CurrentUser is null || SelectedQuiz is null)
        {
            StatusMessage = "Увійдіть та оберіть тест.";
            return;
        }

        if (SelectedQuiz.Questions.Count == 0)
        {
            StatusMessage = "У вибраному тесті немає питань.";
            return;
        }

        if (SelectedQuizAnswers.Count < SelectedQuiz.Questions.Count)
        {
            StatusMessage = "Дайте відповідь на всі питання тесту перед відправкою.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var quizService = scope.ServiceProvider.GetRequiredService<QuizService>();
        var result = await quizService.SubmitAttemptAsync(
            _session.CurrentUser.Id,
            SelectedQuiz.Id,
            new Dictionary<int, int>(SelectedQuizAnswers));

        var status = result.Passed ? "Складено" : "Потрібно повторити";
        var wrongAnswers = SelectedQuiz.Questions
            .Where(q => SelectedQuizAnswers.TryGetValue(q.Id, out var selectedId) &&
                        q.Options.FirstOrDefault(o => o.Id == selectedId)?.IsCorrect != true)
            .ToList();

        var details = wrongAnswers.Count == 0
            ? "Усі відповіді правильні."
            : "Пояснення помилок: " + string.Join(" ", wrongAnswers.Select(q => $"«{q.Text}» — {q.Explanation}"));

        LastQuizSummary = $"Результат: {result.CorrectCount}/{result.TotalQuestions} ({result.Percentage}%) — {status}\n{details}";
        StatusMessage = "Спробу тесту збережено в БД.";
        await LoadStatsAsync();
    }

    public void SaveGeminiSettings()
    {
        _geminiSettings.SaveModelName(GeminiModelInput);
        if (!string.IsNullOrWhiteSpace(GeminiApiKeyInput))
            _geminiSettings.SaveApiKey(GeminiApiKeyInput);
        StatusMessage = $"Модель збережено ({_geminiSettings.ModelName}). Ключ тримається лише в поточній сесії.";
    }

    public void ClearGeminiKey()
    {
        _geminiSettings.ClearApiKey();
        GeminiApiKeyInput = string.Empty;
        StatusMessage = "Ключ Gemini видалено з поточної сесії.";
    }

    public async Task TestGeminiConnectionAsync()
    {
        SaveGeminiSettings();
        using var scope = App.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<GeminiAssistantService>();
        var res = await assistant.TestConnectionAsync();
        AiReply = res.ReplyText;
        StatusMessage = res.ReplyText;
    }

    public async Task AskGeminiAsync()
    {
        if (_session.CurrentUser is null)
        {
            StatusMessage = "Увійдіть в акаунт для збереження історії чату.";
            return;
        }

        SaveGeminiSettings();
        using var scope = App.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<GeminiAssistantService>();
        var res = await assistant.AskAsync(_session.CurrentUser.Id, AiPrompt);
        AiReply = res.ReplyText;
        if (res.Success)
            AiPrompt = string.Empty;
        StatusMessage = res.Success ? "Відповідь отримано." : res.ReplyText;
        await LoadChatHistoryAsync();
    }

    public async Task LoadChatHistoryAsync()
    {
        if (_session.CurrentUser is null)
        {
            ChatHistory.Clear();
            return;
        }

        using var scope = App.Services.CreateScope();
        var assistant = scope.ServiceProvider.GetRequiredService<GeminiAssistantService>();
        var messages = await assistant.GetHistoryAsync(_session.CurrentUser.Id, 50);

        ChatHistory.Clear();
        foreach (var msg in messages)
        {
            var prefix = msg.IsFromAssistant ? "AI" : "Ви";
            ChatHistory.Add($"{prefix} ({msg.CreatedAt.ToLocalTime():HH:mm}): {msg.Message}");
        }
    }

    private async Task LoadCurriculumAndQuizzesAsync()
    {
        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        var quizService = scope.ServiceProvider.GetRequiredService<QuizService>();

        var cats = await curriculum.GetCategoriesAsync();
        Categories.Clear();
        foreach (var c in cats) Categories.Add(c);
        SelectedCategory ??= Categories.FirstOrDefault();

        var quizzes = await quizService.GetQuizzesAsync();
        Quizzes.Clear();
        foreach (var q in quizzes) Quizzes.Add(q);
        SelectedQuiz ??= Quizzes.FirstOrDefault();
    }

    private async Task LoadLessonsForSelectedCategoryAsync()
    {
        Lessons.Clear();
        SelectedLesson = null;
        if (SelectedCategory is null) return;

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        var list = await curriculum.GetLessonsByCategoryAsync(SelectedCategory.Id);
        foreach (var l in list) Lessons.Add(l);
        SelectedLesson = Lessons.FirstOrDefault();
    }

    private async Task RefreshSelectedLessonCompletionAsync()
    {
        if (_session.CurrentUser is null || SelectedLesson is null)
        {
            IsSelectedLessonCompleted = false;
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        var completed = await curriculum.GetCompletedLessonIdsAsync(_session.CurrentUser.Id);
        IsSelectedLessonCompleted = completed.Contains(SelectedLesson.Id);
    }

    private async Task LoadStatsAsync()
    {
        if (_session.CurrentUser is null)
        {
            StatsSummary = "Увійдіть, щоб побачити статистику.";
            TotalCategories = 0;
            TotalLessons = 0;
            CompletedLessons = 0;
            CompletionPercent = 0;
            CompletedQuizzes = 0;
            AverageQuizPercent = 0;
            LastActivity = "Поки немає активності";
            TotalQuizzes = 0;
            QuizAttempts.Clear();
            HasQuizAttempts = false;
            return;
        }

        using var scope = App.Services.CreateScope();
        var stats = scope.ServiceProvider.GetRequiredService<StatsService>();
        var s = await stats.GetUserStatsAsync(_session.CurrentUser.Id);

        TotalCategories = s.TotalCategories;
        TotalLessons = s.TotalLessons;
        CompletedLessons = s.CompletedLessons;
        CompletionPercent = s.CompletionPercent;
        CompletedQuizzes = s.CompletedQuizzes;
        TotalQuizzes = s.TotalQuizzes;
        AverageQuizPercent = s.AverageQuizPercent;
        LastActivity = s.LastActivityUtc is null
            ? "Поки немає активності"
            : s.LastActivityUtc.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

        StatsSummary =
            $"Тем: {s.TotalCategories} · Уроків пройдено: {s.CompletedLessons}/{s.TotalLessons} ({s.CompletionPercent}%) · " +
            $"Тестів: {s.CompletedQuizzes} · Середній бал: {s.AverageQuizPercent}%";
    }

    private void OnSessionChanged()
    {
        IsAuthenticated = _session.IsAuthenticated;
        IsAdmin = _session.IsAdmin;

        NavItems.Clear();
        if (_session.IsAuthenticated)
        {
            NavItems.Add(new NavItem { Key = "Home", Title = "Головна" });
            NavItems.Add(new NavItem { Key = "Learn", Title = "Навчання" });
            NavItems.Add(new NavItem { Key = "Quizzes", Title = "Тестування" });
            NavItems.Add(new NavItem { Key = "Assistant", Title = "AI-асистент" });
            NavItems.Add(new NavItem { Key = "Profile", Title = "Мій кабінет" });
            if (IsAdmin)
                NavItems.Add(new NavItem { Key = "Admin", Title = "Керування матеріалами", AdminOnly = true });
        }

        if (_session.CurrentUser is { } user)
        {
            ProfileName = user.Username;
            ProfileEmail = string.IsNullOrWhiteSpace(user.Email) ? "Email не вказано" : user.Email;
            ProfileRole = user.Role == UserRole.Admin ? "Адміністратор" : "Користувач";
            ProfileCreatedAt = user.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy");
            _ = LoadStatsAsync();
        }
        else
        {
            ProfileName = "Гість";
            ProfileEmail = "Увійдіть в обліковий запис";
            ProfileRole = "Користувач";
            ProfileCreatedAt = "—";
        }
        CurrentUserLabel = _session.CurrentUser is { } u ? $"{u.Username}\n{u.Role}" : "Гість";
    }

    public async Task CreateCategoryAsync()
    {
        if (!IsAdmin || string.IsNullOrWhiteSpace(NewCategoryName))
        {
            StatusMessage = "Введіть назву нового розділу.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.CreateCategoryAsync(NewCategoryName, NewCategoryDescription);
        NewCategoryName = string.Empty;
        NewCategoryDescription = string.Empty;
        StatusMessage = "Розділ додано.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task UpdateCategoryAsync()
    {
        if (!IsAdmin || SelectedCategory is null)
        {
            StatusMessage = "Оберіть розділ для редагування.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.UpdateCategoryAsync(SelectedCategory.Id, EditCategoryName, EditCategoryDescription);
        StatusMessage = "Розділ оновлено.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task DeleteCategoryAsync()
    {
        if (!IsAdmin || SelectedCategory is null)
        {
            StatusMessage = "Оберіть розділ для видалення.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.DeleteCategoryAsync(SelectedCategory.Id);
        StatusMessage = "Розділ видалено.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task UpdateLessonInAdminAsync()
    {
        if (!IsAdmin || SelectedCategory is null || SelectedLesson is null)
        {
            StatusMessage = "Оберіть урок для редагування.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.UpdateLessonAsync(SelectedLesson.Id, SelectedCategory.Id, EditLessonTitle, EditLessonDescription, EditLessonContent);
        StatusMessage = "Урок оновлено.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task DeleteLessonInAdminAsync()
    {
        if (!IsAdmin || SelectedLesson is null)
        {
            StatusMessage = "Оберіть урок для видалення.";
            return;
        }

        using var scope = App.Services.CreateScope();
        var curriculum = scope.ServiceProvider.GetRequiredService<CurriculumService>();
        await curriculum.DeleteLessonAsync(SelectedLesson.Id);
        StatusMessage = "Урок видалено.";
        await LoadCurriculumAndQuizzesAsync();
    }

    public async Task ExportContentAsync()
    {
        if (!IsAdmin)
        {
            StatusMessage = "Експорт доступний адміністратору.";
            return;
        }

        try
        {
            using var scope = App.Services.CreateScope();
            var content = scope.ServiceProvider.GetRequiredService<ContentImportExportService>();
            await content.ExportToFileAsync(ContentJsonPath);
            ContentImportExportStatus = $"Експортовано в: {ContentJsonPath}";
            StatusMessage = ContentImportExportStatus;
        }
        catch (Exception ex)
        {
            ContentImportExportStatus = "Помилка експорту: " + ex.Message;
            StatusMessage = ContentImportExportStatus;
        }
    }

    public async Task ImportContentAsync()
    {
        if (!IsAdmin)
        {
            StatusMessage = "Імпорт доступний адміністратору.";
            return;
        }

        try
        {
            using var scope = App.Services.CreateScope();
            var content = scope.ServiceProvider.GetRequiredService<ContentImportExportService>();
            var result = await content.ImportFromFileAsync(ContentJsonPath);
            ContentImportExportStatus = $"Імпортовано: розділів {result.Categories}, уроків {result.Lessons}, тестів {result.Quizzes}";
            StatusMessage = ContentImportExportStatus;
            await LoadCurriculumAndQuizzesAsync();
        }
        catch (Exception ex)
        {
            ContentImportExportStatus = "Помилка імпорту: " + ex.Message;
            StatusMessage = ContentImportExportStatus;
        }
    }

    public async Task OpenCategoryAsync(Category? category)
    {
        if (category is null) return;
        SelectedCategory = category;
        await LoadLessonsForSelectedCategoryAsync();
        IsLessonCatalogVisible = true;
        IsLessonReaderVisible = false;
    }

    public void OpenLesson(Lesson? lesson)
    {
        if (lesson is null) return;
        SelectedLesson = lesson;
        IsLessonCatalogVisible = false;
        IsLessonReaderVisible = true;
    }

    public void BackToLessonCatalog()
    {
        IsLessonReaderVisible = false;
        IsLessonCatalogVisible = true;
    }

    public void OpenQuiz(Quiz? quiz)
    {
        if (quiz is null) return;
        SelectedQuiz = quiz;
        IsQuizCatalogVisible = false;
        IsQuizPlayerVisible = true;
    }

    public void BackToQuizCatalog()
    {
        IsQuizPlayerVisible = false;
        IsQuizCatalogVisible = true;
    }

    public void SelectQuiz(Quiz? quiz)
    {
        if (quiz is null) return;
        SelectedQuiz = quiz;
    }

    public void StartSelectedQuiz()
    {
        if (SelectedQuiz is null) return;
        IsQuizCatalogVisible = false;
        IsQuizPlayerVisible = true;
    }
}
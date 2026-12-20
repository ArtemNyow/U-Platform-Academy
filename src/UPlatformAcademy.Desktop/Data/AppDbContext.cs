using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using UPlatformAcademy.Desktop.Helpers;
using UPlatformAcademy.Desktop.Models;

namespace UPlatformAcademy.Desktop.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<LessonProgress> LessonProgresses => Set<LessonProgress>();
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();

    public static async Task InitializeDatabaseAsync(AppDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        var lessonSeeds = new (int CategoryId, string Title, string Description, string Content)[ ]
        {
            (1, "Що таке безпілотна платформа", "Базові поняття.", "Безпілотна платформа — система, здатна виконувати рух і завдання без постійного фізичного керування оператором. Вона складається з конструкції, силової установки, бортових систем, сенсорів, зв'язку та програмного забезпечення."),
            (2, "Класи безпілотних платформ", "Огляд типів.", "Основні ознайомчі класи: повітряні, наземні, надводні та підводні платформи. Тип середовища впливає на конструкцію, рушії, живлення, навігацію та вимоги до зв'язку."),
            (3, "Конструктивні вузли", "Рама та компонування.", "Конструкція має тримати навантаження, захищати електроніку та зберігати доступність для обслуговування."),
            (4, "Матеріали та міцність", "Прості принципи механіки.", "Вибір матеріалу враховує міцність, жорсткість, масу, корозію, вібрації та технологію виготовлення."),
            (5, "Бортова електроніка", "Контролери й шини.", "Бортова система об'єднує контролер, живлення, датчики, актуатори та канали зв'язку."),
            (6, "Двигуни і рушії", "Реалізація руху.", "Рушійна установка перетворює енергію в тягу або силу руху для повітряних, наземних і морських платформ."),
            (7, "Системи живлення", "Акумулятори та розподіл.", "Система живлення включає джерело енергії, захисти, перетворювачі напруги та розподільники."),
            (8, "Сенсори", "Вимірювання стану.", "IMU вимірює прискорення й кутову швидкість, барометр — тиск, компас — напрям, GNSS — позицію."),
            (9, "Навігація", "Позиція та орієнтація.", "Навігаційна система оцінює положення і напрям платформи за GNSS, інерцією й іншими джерелами."),
            (10, "Зв'язок", "Канал і телеметрія.", "Канал зв'язку передає команди й телеметрію. Важливі дальність, затримка, завади та поведінка при втраті зв'язку."),
            (11, "Програмне керування", "Режими й стабілізація.", "Програмне забезпечення реалізує стабілізацію, планування дій і логування у ручному чи автоматичному режимі."),
            (12, "Автоматизація", "Маршрути й сценарії.", "Автоматизація задає послідовність сценаріїв, перевірки й аварійні дії для безпілотної платформи."),
            (13, "Інтеграція систем", "Сумісність компонентів.", "Інтеграція перевіряє напругу, протоколи, механічні кріплення, кабелі й режими живлення компонентів."),
            (14, "Технічне обслуговування", "Профілактика й діагностика.", "Обслуговування включає огляд, чищення, калібрування, перевірку з'єднань і журналювання дефектів."),
            (15, "Відповідальна експлуатація", "Ризики й безпека.", "Перед застосуванням перевіряють локацію, погоду, перешкоди, стан акумулятора й зв'язку та аварійні умови.")
        };

        foreach (var seed in lessonSeeds)
        {
            if (!await db.Lessons.AnyAsync(l => l.CategoryId == seed.CategoryId))
            {
                db.Lessons.Add(new Lesson
                {
                    CategoryId = seed.CategoryId,
                    Title = seed.Title,
                    Description = seed.Description,
                    Content = seed.Content,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        var categories = await db.Categories.OrderBy(c => c.SortOrder).ToListAsync();
        foreach (var category in categories)
        {
            if (await db.Quizzes.AnyAsync(q => q.CategoryId == category.Id))
                continue;

            var quiz = new Quiz
            {
                CategoryId = category.Id,
                Title = $"Контроль: {category.Name}",
                Description = $"Перевірка знань з теми «{category.Name}»."
            };

            quiz.Questions.Add(new Question
            {
                Text = $"Яке ключове призначення теми «{category.Name}» у системі безпілотної платформи?",
                Explanation = "Тема описує один із необхідних елементів інженерії безпілотної платформи: конструкцію, живлення, керування, навігацію, зв'язок або безпеку.",
                Options =
                {
                    new AnswerOption { Text = "Сприяє інтеграції та безпечній роботі платформи", IsCorrect = true },
                    new AnswerOption { Text = "Не впливає на роботу платформи", IsCorrect = false },
                    new AnswerOption { Text = "Має значення лише для естетики", IsCorrect = false }
                }
            });
            quiz.Questions.Add(new Question
            {
                Text = $"На чому слід спиратися під час вивчення теми «{category.Name}»?",
                Explanation = "Рішення в безпілотних платформах повинні ґрунтуватися на вимогах, даних і перевірених межах компонента.",
                Options =
                {
                    new AnswerOption { Text = "На вимогах, технічних даних та перевірених межах", IsCorrect = true },
                    new AnswerOption { Text = "Лише на випадковій здогадці", IsCorrect = false },
                    new AnswerOption { Text = "На повному ігноруванні безпеки", IsCorrect = false }
                }
            });

            db.Quizzes.Add(quiz);
        }

        if (!await db.Quizzes.AnyAsync())
        {
            var quiz = new Quiz { CategoryId = 1, Title = "Базовий контроль знань", Description = "Перевірка основних понять безпілотних платформ." };
            quiz.Questions.Add(new Question
            {
                Text = "Що є основним принципом безпілотної платформи?",
                Explanation = "Безпілотна платформа здатна виконувати завдання без постійного фізичного керування оператором.",
                Options =
                {
                    new AnswerOption { Text = "Повне керування оператором у реальному часі", IsCorrect = false },
                    new AnswerOption { Text = "Виконання завдань без постійного фізичного керування", IsCorrect = true },
                    new AnswerOption { Text = "Відсутність будь-яких електронних компонентів", IsCorrect = false }
                }
            });
            quiz.Questions.Add(new Question
            {
                Text = "Які дані найчастіше вимірює IMU?",
                Explanation = "IMU вимірює прискорення та кутову швидкість руху платформи.",
                Options =
                {
                    new AnswerOption { Text = "Прискорення та кутову швидкість", IsCorrect = true },
                    new AnswerOption { Text = "Тільки висоту над рівнем моря", IsCorrect = false },
                    new AnswerOption { Text = "Лише колір навколишнього середовища", IsCorrect = false }
                }
            });
            quiz.Questions.Add(new Question
            {
                Text = "Що важливо перевірити перед запуском?",
                Explanation = "Перед запуском перевіряють локацію, стан системи, живлення, зв'язок і наявність аварійних умов.",
                Options =
                {
                    new AnswerOption { Text = "Тільки зовнішній вигляд корпусу", IsCorrect = false },
                    new AnswerOption { Text = "Локацію, живлення, зв'язок і аварійні умови", IsCorrect = true },
                    new AnswerOption { Text = "Виключно назву платформи", IsCorrect = false }
                }
            });
            db.Quizzes.Add(quiz);
        }

        await db.SaveChangesAsync();

        await ExpandedCurriculumSeed.SeedAsync(db);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS ChatMessages (
                Id INTEGER NOT NULL CONSTRAINT PK_ChatMessages PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                Message TEXT NOT NULL,
                IsFromAssistant INTEGER NOT NULL,
                CreatedAt TEXT NOT NULL,
                CONSTRAINT FK_ChatMessages_Users_UserId FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE
            );
            CREATE INDEX IF NOT EXISTS IX_ChatMessages_UserId_CreatedAt ON ChatMessages (UserId, CreatedAt);
            """);
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite($"Data Source={AppPaths.GetDatabasePath()}");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<LessonProgress>()
            .HasIndex(lp => new { lp.UserId, lp.LessonId })
            .IsUnique();

        modelBuilder.Entity<ChatMessage>()
            .HasIndex(m => new { m.UserId, m.CreatedAt });

        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, SortOrder = 1, Name = "Вступ до безпілотних платформ", Description = "Базові поняття, класифікація та сфери застосування." },
            new Category { Id = 2, SortOrder = 2, Name = "Типи безпілотних платформ", Description = "Повітряні, наземні, надводні та підводні платформи." },
            new Category { Id = 3, SortOrder = 3, Name = "Основні конструктивні елементи", Description = "Рами, корпуси, вузли кріплення та компонування." },
            new Category { Id = 4, SortOrder = 4, Name = "Матеріали та механіка конструкцій", Description = "Композити, метали, міцність, вібрації та балансування." },
            new Category { Id = 5, SortOrder = 5, Name = "Електроніка та бортові системи", Description = "Контролери, шини даних, розподіл живлення та захист." },
            new Category { Id = 6, SortOrder = 6, Name = "Двигуни та силові установки", Description = "Мотори, регулятори, гвинти та рушії." },
            new Category { Id = 7, SortOrder = 7, Name = "Системи живлення", Description = "Акумулятори, BMS, розрахунки автономності." },
            new Category { Id = 8, SortOrder = 8, Name = "Сенсори та вимірювальні системи", Description = "IMU, барометри, компаси, лідари, ехолоти." },
            new Category { Id = 9, SortOrder = 9, Name = "Навігація та орієнтація", Description = "GNSS, інерціальна навігація, візуальне позиціювання." },
            new Category { Id = 10, SortOrder = 10, Name = "Системи зв'язку", Description = "Радіоканали, телеметрія, завадостійкість та затримки." },
            new Category { Id = 11, SortOrder = 11, Name = "Програмне забезпечення та системи керування", Description = "Прошивки, стабілізація, режими польоту/руху." },
            new Category { Id = 12, SortOrder = 12, Name = "Основи автоматизації", Description = "Маршрути, телеметрійні сценарії та аварійні дії." },
            new Category { Id = 13, SortOrder = 13, Name = "Інтеграція компонентів", Description = "Схемотехніка, кабель-менеджмент, перевірка сумісності." },
            new Category { Id = 14, SortOrder = 14, Name = "Технічне обслуговування", Description = "Регламенти, діагностика, калібрування та ремонт." },
            new Category { Id = 15, SortOrder = 15, Name = "Безпека та відповідальна експлуатація", Description = "Правила, ризики, протоколи перевірок перед стартом." }
        );

        modelBuilder.Entity<Lesson>().HasData(
            new Lesson { Id = 1, CategoryId = 1, Title = "Що таке безпілотна платформа", Description = "Базові поняття.", Content = "Безпілотна платформа — система, здатна виконувати рух і завдання без постійного фізичного керування оператором. Вона складається з конструкції, силової установки, бортових систем, сенсорів, зв'язку та програмного забезпечення." },
            new Lesson { Id = 2, CategoryId = 2, Title = "Класи безпілотних платформ", Description = "Огляд типів.", Content = "Основні ознайомчі класи: повітряні, наземні, надводні та підводні платформи. Тип середовища впливає на конструкцію, рушії, живлення, навігацію та вимоги до зв'язку." },
            new Lesson { Id = 3, CategoryId = 3, Title = "Конструктивні вузли", Description = "Рама та компонування.", Content = "Конструкція має тримати навантаження, захищати електроніку та зберігати доступність для обслуговування. Важливі рама, корпус, кріплення, редукції навантажень і взаємне компонування." },
            new Lesson { Id = 4, CategoryId = 4, Title = "Матеріали та міцність", Description = "Прості принципи механіки.", Content = "Вибір матеріалу враховує міцність, жорсткість, масу, корозію, вібрації та технологію виготовлення. Конструктор оцінює навантаження і запас міцності без зайвого перевантаження конструкції." },
            new Lesson { Id = 5, CategoryId = 5, Title = "Бортова електроніка", Description = "Контролери й шини.", Content = "Бортова система об'єднує контролер, живлення, датчики, актуатори та канали зв'язку. Типові шини даних дозволяють передавати команди й телеметрію з чіткими рівнями напруги та протоколами." },
            new Lesson { Id = 6, CategoryId = 6, Title = "Двигуни і рушії", Description = "Реалізація руху.", Content = "Рушійна установка перетворює енергію в тягу або силу руху. Для повітряних платформ поширені електричні мотори й пропелери, для наземних — колеса або гусениці, для морських — гребні гвинти." },
            new Lesson { Id = 7, CategoryId = 7, Title = "Системи живлення", Description = "Акумулятори та розподіл.", Content = "Система живлення включає джерело енергії, захисти, перетворювачі напруги та розподільники. Акумулятори потребують контролю заряду, розряду, температури й стану з'єднань." },
            new Lesson { Id = 8, CategoryId = 8, Title = "Сенсори", Description = "Вимірювання стану.", Content = "IMU вимірює прискорення й кутову швидкість, барометр — тиск, компас — напрям, GNSS — позицію. Сенсори мають похибки, тому дані часто фільтрують і перевіряють на відповідність фізичним обмеженням." },
            new Lesson { Id = 9, CategoryId = 9, Title = "Навігація", Description = "Позиція та орієнтація.", Content = "Навігаційна система оцінює положення і напрям платформи. Інерціальна навігація доповнює GNSS і візуальні або акустичні джерела даних, особливо там, де зовнішній сигнал недоступний." },
            new Lesson { Id = 10, CategoryId = 10, Title = "Зв'язок", Description = "Канал і телеметрія.", Content = "Канал зв'язку передає команди й телеметрію. Важливі дальність, затримка, перешкоди, резервування, шифрування і поведінка системи при втраті зв'язку." },
            new Lesson { Id = 11, CategoryId = 11, Title = "Програмне керування", Description = "Режими й стабілізація.", Content = "Програмне забезпечення реалізує управління, стабілізацію, планування дій і логування. Контролер може працювати в ручному, напівавтоматичному та автоматичному режимах." },
            new Lesson { Id = 12, CategoryId = 12, Title = "Автоматизація", Description = "Маршрути й сценарії.", Content = "Автоматизація задає послідовність сценаріїв без постійного втручання оператора. Безпечні сценарії включають перевірки, умови переходу, аварійні дії та можливість ручного перехоплення." },
            new Lesson { Id = 13, CategoryId = 13, Title = "Інтеграція систем", Description = "Сумісність компонентів.", Content = "Інтеграція перевіряє сумісність напруги, протоколів, механічних кріплень, кабелів і режимів живлення. Після складання проводять поступові наземні та обмежені польові випробування." },
            new Lesson { Id = 14, CategoryId = 14, Title = "Технічне обслуговування", Description = "Профілактика й діагностика.", Content = "Обслуговування включає огляд, чищення, калібрування, перевірку з'єднань і журналювання дефектів. Регламент зменшує ймовірність відмови під час експлуатації." },
            new Lesson { Id = 15, CategoryId = 15, Title = "Відповідальна експлуатація", Description = "Ризики й безпека.", Content = "Перед застосуванням перевіряють локацію, погоду, перешкоди, стан акумулятора й зв'язку. Експлуатація повинна враховувати людей, майно та навколишнє середовище." }
        );

        modelBuilder.Entity<Quiz>().HasData(
            new Quiz { Id = 1, CategoryId = 1, Title = "Базовий контроль знань", Description = "Перевірка основних понять безпілотних платформ." }
        );

        modelBuilder.Entity<Question>().HasData(
            new Question { Id = 1, QuizId = 1, Text = "Що є основним принципом безпілотної платформи?", Explanation = "Безпілотна платформа здатна виконувати завдання без постійного фізичного керування оператором." },
            new Question { Id = 2, QuizId = 1, Text = "Які дані найчастіше вимірює IMU?", Explanation = "IMU вимірює прискорення та кутову швидкість руху платформи." },
            new Question { Id = 3, QuizId = 1, Text = "Що важливо перевірити перед запуском?", Explanation = "Перед запуском перевіряють локацію, стан системи, живлення, зв'язок і наявність аварійних умов." }
        );

        modelBuilder.Entity<AnswerOption>().HasData(
            new AnswerOption { Id = 1, QuestionId = 1, Text = "Повне керування оператором у реальному часі", IsCorrect = false },
            new AnswerOption { Id = 2, QuestionId = 1, Text = "Виконання завдань без постійного фізичного керування", IsCorrect = true },
            new AnswerOption { Id = 3, QuestionId = 1, Text = "Відсутність будь-яких електронних компонентів", IsCorrect = false },
            new AnswerOption { Id = 4, QuestionId = 2, Text = "Прискорення та кутову швидкість", IsCorrect = true },
            new AnswerOption { Id = 5, QuestionId = 2, Text = "Тільки висоту над рівнем моря", IsCorrect = false },
            new AnswerOption { Id = 6, QuestionId = 2, Text = "Лише колір навколишнього середовища", IsCorrect = false },
            new AnswerOption { Id = 7, QuestionId = 3, Text = "Тільки зовнішній вигляд корпусу", IsCorrect = false },
            new AnswerOption { Id = 8, QuestionId = 3, Text = "Локацію, живлення, зв'язок і аварійні умови", IsCorrect = true },
            new AnswerOption { Id = 9, QuestionId = 3, Text = "Виключно назву платформи", IsCorrect = false }
        );
    }
}
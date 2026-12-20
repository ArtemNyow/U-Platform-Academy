# U-Platform Academy

Навчальний desktop-застосунок українською мовою для ознайомлення з основами інженерії безпілотних платформ.

У розширеній навчальній бібліотеці: 15 тематичних модулів, 45 детальних уроків і 15 поглиблених тестів із 10 питаннями в кожному (150 питань).

## Технології

- C# та .NET 10
- Avalonia UI
- MVVM
- SQLite
- Entity Framework Core
- Google.GenAI SDK

## Встановлення

1. Встановіть .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0
2. Встановіть VS Code та розширення C# Dev Kit/C#.
3. Відкрийте папку проєкту у VS Code.

## Запуск

```bash
dotnet restore UPlatformAcademy.slnx
dotnet run --project src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj
```

Під час першого запуску створіть обліковий запис першого адміністратора.

## База даних

Файл SQLite зберігається в системній папці даних користувача:

- Windows: `%LOCALAPPDATA%\UPlatformAcademy\uplatform_academy.db`
- Linux/macOS: папка LocalApplicationData середовища .NET у теках даних користувача.

База та початкові теми/уроки створюються автоматично.

## Gemini API

1. Перейдіть до Google AI Studio: https://aistudio.google.com/app/apikey
2. Створіть API-ключ Gemini.
3. У розділі «AI-асистент» введіть ключ і натисніть «Перевірити».

Ключ тримається тільки в пам'яті поточного запуску і не записується в конфігурацію чи Git. При перезапуску програми введіть його знову.

У застосунку використовується фіксована модель `gemini-3.5-flash`; вибір версії від користувача не потрібний.

## Публікація

Збірка для поточної системи:

```bash
dotnet publish src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj -c Release -o publish
```

Окремі RID-збірки:

```bash
dotnet publish src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
dotnet publish src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj -c Release -r linux-x64 --self-contained true -o publish/linux-x64
dotnet publish src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj -c Release -r osx-x64 --self-contained true -o publish/osx-x64
dotnet publish src/UPlatformAcademy.Desktop/UPlatformAcademy.Desktop.csproj -c Release -r osx-arm64 --self-contained true -o publish/osx-arm64
```

## Формат JSON для матеріалів і тестів

Увійдіть як адміністратор і відкрийте «Керування матеріалами». Натисніть «Експортувати JSON», відредагуйте отриманий файл у будь-якому текстовому редакторі та натисніть «Імпортувати JSON».

Скорочений приклад:

```json
{
  "version": 1,
  "replaceExisting": true,
  "categories": [
    {
      "name": "Вступ до безпілотних платформ",
      "description": "Базові поняття",
      "lessons": [
        {
          "title": "Що таке БП",
          "description": "Короткий опис",
          "content": "Повний текст уроку"
        }
      ],
      "quizzes": [
        {
          "title": "Контрольний тест",
          "description": "Опис тесту",
          "questions": [
            {
              "text": "Текст питання?",
              "explanation": "Пояснення правильної відповіді",
              "options": [
                { "text": "Правильна відповідь", "isCorrect": true },
                { "text": "Неправильна відповідь", "isCorrect": false }
              ]
            }
          ]
        }
      ]
    }
  ]
}
```

Імпорт оновлює записи за однаковими назвами розділів, уроків і тестів. Нові назви створюють нові записи.

### Режими імпорту

- `replaceExisting: false` (або без поля) — оновлює наявні назви розділів, уроків і тестів і додає нові записи. Старі записи, відсутні у JSON-файлі, залишаються.
- `replaceExisting: true` — повністю замінює курс усім вмістом JSON-файлу. Попередні теми, уроки, тести, прогрес уроків і результати тестів видаляються; облікові записи користувачів залишаються.

Повну заміну краще використовувати лише після експорту резервної копії.

Готовий шаблон промпта для генерації великого курсу, перевірки JSON і перевірки тестових питань: [docs/CONTENT_GENERATION.md](docs/CONTENT_GENERATION.md).

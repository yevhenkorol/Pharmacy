using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Pharmacy
{
    internal class Program
    {
        const int Capacity = 100;

        // паралельні масиви
        static int[] ids = new int[Capacity];
        static string[] names = new string[Capacity];
        static string[] manufacturers = new string[Capacity];
        static int[] formIds = new int[Capacity];
        static int[] quantities = new int[Capacity];
        static double[] prices = new double[Capacity];
        static int[] shelfLifeDays = new int[Capacity];
        static bool[] byPrescription = new bool[Capacity];

        static int count = 0;  // кількість записів
        static int nextId = 1; // наступний код

        const int FormCapacity = 20;

        // довідник форм випуску
        static int[] formRefIds = new int[FormCapacity];
        static string[] formRefNames = new string[FormCapacity];
        static bool[] formRefActive = new bool[FormCapacity];

        static int formRefCount = 0;  // кількість форм
        static int nextFormRefId = 1; // наступний код форми

        const int UserCapacity = 50;

        // користувачі застосунку
        static int[] userIds = new int[UserCapacity];
        static string[] userLogins = new string[UserCapacity];
        static int[] userHashes = new int[UserCapacity];
        static string[] userFullNames = new string[UserCapacity];
        static string[] userRoles = new string[UserCapacity];
        static bool[] userActive = new bool[UserCapacity];

        static int userCount = 0;       // кількість користувачів
        static int nextUserId = 1;      // наступний код користувача
        static int currentUserIndex = -1; // індекс увійшовшого користувача
        static bool hasUnsavedChanges = false; // чи є незбережені зміни

        const string CsvSeparator = ";"; // роздільник CSV для Excel

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine($"Папка даних: {AppContext.BaseDirectory}");

            LoadAllData(true);
            EnsureDefaultAdmin();
            if (!AuthLoop())
            {
                Console.WriteLine("До побачення.");
                return;
            }

            bool running = true;
            while (running)
            {
                ShowMenu();
                string choice = (Console.ReadLine() ?? "").Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": ShowAllMedicines(); Pause(); break;
                    case "2": AddMedicine(); Pause(); break;
                    case "3": SearchMedicines(); Pause(); break;
                    case "4": EditMedicine(); Pause(); break;
                    case "5": DeleteMedicine(ref count); Pause(); break;
                    case "6": ShowPivotTable(); Pause(); break;
                    case "7": SaveAllData(false); Pause(); break;
                    case "8": LoadAllData(false); Pause(); break;
                    case "9": ManageCsv(); Pause(); break;
                    case "10": ManageForms(); Pause(); break;
                    case "11": ShowSummary(); Pause(); break;
                    case "12": FillSampleData(); Pause(); break;
                    case "13": ChangePassword(); Pause(); break;
                    case "14": ShowCharCodesDemo(); Pause(); break;
                    case "15": ShowAbout(); Pause(); break;
                    case "0": ConfirmSaveOnExit(); running = false; break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        static void ShowMenu()
        {
            Console.WriteLine("=== Аптека ===");
            if (currentUserIndex >= 0)
            {
                Console.WriteLine($"Користувач: {userLogins[currentUserIndex]} ({userRoles[currentUserIndex]})");
            }

            Console.WriteLine("1 — показати всі записи");
            if (IsAdmin()) Console.WriteLine("2 — додати запис");
            Console.WriteLine("3 — знайти за умовою");
            if (IsAdmin()) Console.WriteLine("4 — змінити запис");
            if (IsAdmin()) Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — зведена таблиця");
            if (IsAdmin()) Console.WriteLine("7 — зберегти у файл");
            if (IsAdmin()) Console.WriteLine("8 — завантажити з файлу");
            if (IsAdmin()) Console.WriteLine("9 — експорт / імпорт CSV");
            if (IsAdmin()) Console.WriteLine("10 — довідник форм випуску");
            Console.WriteLine("11 — підсумки");
            if (IsAdmin()) Console.WriteLine("12 — заповнити тестовими даними");
            Console.WriteLine("13 — змінити пароль");
            Console.WriteLine("14 — дослід кодів символів");
            Console.WriteLine("15 — довідка");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true); // приховати символ
            Console.Clear();
        }

        static void ShowAbout()
        {
            Console.WriteLine("Тема проєкту: Аптека (облік лікарських засобів).");
            Console.WriteLine("Сутності: Користувач, Лікарський засіб, Форма випуску (довідник).");
            Console.WriteLine();
            Console.WriteLine("Головна сутність: Лікарський засіб. Полів: 8.");
            Console.WriteLine("  int    код");
            Console.WriteLine("  string назва");
            Console.WriteLine("  string виробник");
            Console.WriteLine("  int    код форми випуску (з довідника)");
            Console.WriteLine("  int    кількість");
            Console.WriteLine("  double ціна");
            Console.WriteLine("  int    термін придатності");
            Console.WriteLine("  bool   чи за рецептом");
            Console.WriteLine();
            Console.WriteLine("Підсумок: ліки, у яких термін придатності спливає за 30 днів.");
        }

        // дослід кодів Unicode та байтів UTF-8
        static void ShowCharCodesDemo()
        {
            Console.Write("Введіть рядок для досліду: ");
            string text = Console.ReadLine() ?? "";
            if (text.Length == 0)
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }
            PrintCharCodes(text);
        }

        // таблиця кодів і байтів символів рядка
        static void PrintCharCodes(string text)
        {
            Console.WriteLine($"{"Символ",-8}{"Код",10}{"Байт (UTF-8)",15}");
            PrintLine(33);

            int symbolCount = 0;
            for (int i = 0; i < text.Length; i++)
            {
                int code;
                string symbol;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    code = char.ConvertToUtf32(text[i], text[i + 1]);
                    symbol = text.Substring(i, 2);
                    i++;
                }
                else
                {
                    code = (int)text[i];
                    symbol = text[i].ToString();
                }

                int bytes = Encoding.UTF8.GetByteCount(symbol);
                Console.WriteLine($"{symbol,-8}{code,10}{bytes,15}");
                symbolCount++;
            }

            Console.WriteLine($"\nСимволів: {symbolCount} (Length: {text.Length}), байтів у UTF-8: {Encoding.UTF8.GetByteCount(text)}.");
        }

        // відбиток пароля за кодами символів
        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }
            return hash;
        }

        // створення першого адміністратора для порожнього сховища
        static void EnsureDefaultAdmin()
        {
            if (userCount > 0)
            {
                return;
            }

            userIds[0] = nextUserId;
            userLogins[0] = "admin";
            userHashes[0] = PasswordHash("admin123");
            userFullNames[0] = "Адміністратор";
            userRoles[0] = "адміністратор";
            userActive[0] = true;

            userCount = 1;
            nextUserId++;
        }

        // цикл входу або реєстрації до доступу в меню
        static bool AuthLoop()
        {
            while (currentUserIndex == -1)
            {
                Console.WriteLine("=== Вхід у систему «Аптека» ===");
                Console.WriteLine("1 — увійти");
                Console.WriteLine("2 — зареєструватися");
                Console.WriteLine("0 — вихід");
                Console.Write("Ваш вибір: ");
                string choice = (Console.ReadLine() ?? "").Trim();
                Console.WriteLine();

                if (choice == "1")
                {
                    int idx = Login();
                    if (idx != -1)
                    {
                        currentUserIndex = idx;
                        Console.WriteLine($"Вітаємо, {userFullNames[idx]} ({userRoles[idx]})!");
                        Pause();
                        return true;
                    }
                }
                else if (choice == "2")
                {
                    Register();
                }
                else if (choice == "0")
                {
                    return false;
                }
                else
                {
                    Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                }
                Console.WriteLine();
            }
            return true;
        }

        // реєстрація з консолі
        static bool Register()
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string login = ReadLogin("Логін (3-20 символів, без пробілів): ");
            string password = ReadPassword("Пароль (мін. 4 символи): ");
            string fullName = ReadName("Прізвище та ім'я: ");

            return TryRegister(login, password, fullName);
        }

        // створення нового користувача з роллю "користувач"
        static bool TryRegister(string login, string password, string fullName)
        {
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }

            string cleanLogin = (login ?? "").Trim();
            if (cleanLogin.Length < 3 || cleanLogin.Length > 20 || cleanLogin.Contains(" "))
            {
                Console.WriteLine("Логін має бути від 3 до 20 символів без пробілів.");
                return false;
            }

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(userLogins[i], cleanLogin, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Такий логін уже зайнятий.");
                    return false;
                }
            }

            if ((password ?? "").Length < 4)
            {
                Console.WriteLine("Пароль закороткий (мінімум 4 символи).");
                return false;
            }

            string cleanName = Normalize(fullName);
            if (!LooksLikeName(cleanName))
            {
                Console.WriteLine("Некоректне прізвище та ім'я.");
                return false;
            }

            userIds[userCount] = nextUserId;
            userLogins[userCount] = cleanLogin;
            userHashes[userCount] = PasswordHash(password);
            userFullNames[userCount] = cleanName;
            userRoles[userCount] = "користувач"; // роль при реєстрації завжди звичайна
            userActive[userCount] = true;

            userCount++;
            nextUserId++;
            hasUnsavedChanges = true;

            Console.WriteLine($"Користувача {cleanLogin} створено.");
            return true;
        }

        // вхід із консолі
        static int Login()
        {
            string login = ReadText("Логін: ");
            string password = ReadPassword("Пароль: ");
            return TryLogin(login, password);
        }

        // перевірка логіна й відбитка пароля
        static int TryLogin(string login, string password)
        {
            int hash = PasswordHash(password ?? "");
            string cleanLogin = (login ?? "").Trim();

            for (int i = 0; i < userCount; i++)
            {
                if (string.Equals(userLogins[i], cleanLogin, StringComparison.OrdinalIgnoreCase)
                    && userHashes[i] == hash
                    && userActive[i])
                {
                    return i;
                }
            }

            // одне повідомлення на обидві помилки
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        // перевірка ролі адміністратора
        static bool IsAdmin()
        {
            return currentUserIndex >= 0 && userRoles[currentUserIndex] == "адміністратор";
        }

        // заборона дії без прав адміністратора
        static bool RequireAdmin()
        {
            if (IsAdmin())
            {
                return true;
            }
            Console.WriteLine("Доступ заборонено: потрібні права адміністратора.");
            return false;
        }

        // зміна пароля поточного користувача
        static void ChangePassword()
        {
            if (currentUserIndex < 0)
            {
                return;
            }

            string oldPass = ReadPassword("Поточний пароль: ");
            string newPass = ReadPassword("Новий пароль (мін. 4 символи): ");
            string confirm = ReadPassword("Повторіть новий пароль: ");
            TryChangePassword(currentUserIndex, oldPass, newPass, confirm);
        }

        static bool TryChangePassword(int userIndex, string oldPassword, string newPassword, string confirmPassword)
        {
            if (userIndex < 0 || userIndex >= userCount)
            {
                return false;
            }

            if (userHashes[userIndex] != PasswordHash(oldPassword ?? ""))
            {
                Console.WriteLine("Неправильний поточний пароль.");
                return false;
            }

            if ((newPassword ?? "").Length < 4)
            {
                Console.WriteLine("Новий пароль закороткий (мінімум 4 символи).");
                return false;
            }

            if (newPassword != confirmPassword)
            {
                Console.WriteLine("Нові паролі не збігаються.");
                return false;
            }

            userHashes[userIndex] = PasswordHash(newPassword);
            hasUnsavedChanges = true;
            Console.WriteLine("Пароль успішно змінено.");
            return true;
        }

        // шлях до файлу поруч із програмою
        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        // перетворення запису на рядок із роздільником ';'
        static string RecordToLine(int i)
        {
            return ids[i] + ";"
                + names[i] + ";"
                + manufacturers[i] + ";"
                + formIds[i] + ";"
                + quantities[i] + ";"
                + prices[i].ToString(CultureInfo.InvariantCulture) + ";"
                + shelfLifeDays[i] + ";"
                + byPrescription[i];
        }

        // збереження записів у файл
        static bool SaveRecords()
        {
            string path = PathTo("records.txt");
            string[] lines = new string[count];

            for (int i = 0; i < count; i++)
            {
                lines[i] = RecordToLine(i);
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено записів: {count}.");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти записи: {e.Message}");
                return false;
            }
        }

        // завантаження записів із файлу через StreamReader
        static void LoadRecords()
        {
            string path = PathTo("records.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл записів не знайдено, починаємо з порожнього сховища.");
                return;
            }

            count = 0;
            nextId = 1;
            int skipped = 0;

            try
            {
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        if (count == Capacity) break;

                        string[] parts = line.Split(';');
                        if (parts.Length != 8)
                        {
                            skipped++;
                            continue;
                        }

                        if (!int.TryParse(parts[0], out int id)
                            || !int.TryParse(parts[3], out int formId)
                            || !int.TryParse(parts[4], out int quantity)
                            || !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double price)
                            || !int.TryParse(parts[6], out int shelfLife)
                            || !bool.TryParse(parts[7], out bool prescription))
                        {
                            skipped++;
                            continue;
                        }

                        ids[count] = id;
                        names[count] = parts[1];
                        manufacturers[count] = parts[2];
                        formIds[count] = formId;
                        quantities[count] = quantity;
                        prices[count] = price;
                        shelfLifeDays[count] = shelfLife;
                        byPrescription[count] = prescription;

                        count++;
                        if (id >= nextId) nextId = id + 1;
                    }
                }

                Console.WriteLine($"Завантажено записів: {count}. Пропущено битих: {skipped}.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати записи: {e.Message}");
            }
        }

        // збереження довідника форм у файл
        static bool SaveForms()
        {
            string path = PathTo("forms.txt");
            string[] lines = new string[formRefCount];

            for (int i = 0; i < formRefCount; i++)
            {
                lines[i] = formRefIds[i] + ";" + formRefNames[i] + ";" + formRefActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено форм: {formRefCount}.");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти довідник: {e.Message}");
                return false;
            }
        }

        // завантаження довідника форм із файлу
        static void LoadForms()
        {
            string path = PathTo("forms.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл довідника не знайдено.");
                return;
            }

            formRefCount = 0;
            nextFormRefId = 1;

            try
            {
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        if (formRefCount == FormCapacity) break;

                        string[] parts = line.Split(';');
                        if (parts.Length != 3) continue;

                        if (!int.TryParse(parts[0], out int id) || !bool.TryParse(parts[2], out bool active))
                        {
                            continue;
                        }

                        formRefIds[formRefCount] = id;
                        formRefNames[formRefCount] = parts[1];
                        formRefActive[formRefCount] = active;
                        formRefCount++;
                        if (id >= nextFormRefId) nextFormRefId = id + 1;
                    }
                }
                Console.WriteLine($"Завантажено форм: {formRefCount}.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати довідник: {e.Message}");
            }
        }

        // збереження користувачів у файл
        static bool SaveUsers()
        {
            string path = PathTo("users.txt");
            string[] lines = new string[userCount];

            for (int i = 0; i < userCount; i++)
            {
                lines[i] = userIds[i] + ";"
                    + userLogins[i] + ";"
                    + userHashes[i] + ";"
                    + userFullNames[i] + ";"
                    + userRoles[i] + ";"
                    + userActive[i];
            }

            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено користувачів: {userCount}.");
                return true;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти користувачів: {e.Message}");
                return false;
            }
        }

        // завантаження користувачів із файлу
        static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл користувачів не знайдено.");
                return;
            }

            userCount = 0;
            nextUserId = 1;

            try
            {
                using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        if (userCount == UserCapacity) break;

                        string[] parts = line.Split(';');
                        if (parts.Length != 6) continue;

                        if (!int.TryParse(parts[0], out int id)
                            || !int.TryParse(parts[2], out int hash)
                            || !bool.TryParse(parts[5], out bool active))
                        {
                            continue;
                        }

                        userIds[userCount] = id;
                        userLogins[userCount] = parts[1];
                        userHashes[userCount] = hash;
                        userFullNames[userCount] = parts[3];
                        userRoles[userCount] = parts[4];
                        userActive[userCount] = active;
                        userCount++;
                        if (id >= nextUserId) nextUserId = id + 1;
                    }
                }
                Console.WriteLine($"Завантажено користувачів: {userCount}.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати користувачів: {e.Message}");
            }
        }

        // збереження всіх трьох сутностей
        static bool SaveAllData(bool silentAuth)
        {
            if (!silentAuth && !RequireAdmin()) return false;
            bool okForms = SaveForms();
            bool okRecords = SaveRecords();
            bool okUsers = SaveUsers();
            if (okForms && okRecords && okUsers)
            {
                hasUnsavedChanges = false;
                return true;
            }
            return false;
        }

        // завантаження: спочатку довідник, потім записи і користувачі
        static void LoadAllData(bool silentAuth)
        {
            if (!silentAuth && !RequireAdmin()) return;
            LoadForms();
            LoadRecords();
            LoadUsers();
            EnsureDefaultAdmin();
            hasUnsavedChanges = false;
        }

        // запит на збереження при виході
        static void ConfirmSaveOnExit()
        {
            if (!hasUnsavedChanges) return;
            if (ReadBool("Є незбережені зміни. Зберегти перед виходом? (так/ні): "))
            {
                SaveAllData(true);
            }
        }

        // підменю експорту та імпорту CSV
        static void ManageCsv()
        {
            if (!RequireAdmin()) return;
            Console.WriteLine("=== Робота з CSV ===");
            Console.WriteLine("1 — експорт у records.csv");
            Console.WriteLine("2 — імпорт із CSV");
            int action = ReadInt("Ваш вибір (1-2): ", 1, 2);
            Console.WriteLine();

            if (action == 1) ExportCsv();
            else ImportCsvMenu();
        }

        // екранування лапок, роздільника й перенесень
        static string EscapeCsv(string value)
        {
            if (value == null) return "";

            bool needQuotes = value.Contains(CsvSeparator)
                || value.Contains("\"")
                || value.Contains("\n")
                || value.Contains("\r");

            if (!needQuotes) return value;

            // спочатку подвоюємо внутрішні лапки, потім огортаємо
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        // експорт записів у CSV за замовчуванням
        static void ExportCsv()
        {
            if (!RequireAdmin()) return;
            ExportCsv(PathTo("records.csv"));
        }

        // експорт записів у вказаний CSV-файл
        static bool ExportCsv(string path)
        {
            string[] lines = new string[count + 1];
            lines[0] = string.Join(CsvSeparator,
                "Код", "Назва", "Виробник", "Код форми",
                "Кількість", "Ціна", "Термін (днів)", "За рецептом");

            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(CsvSeparator,
                    ids[i].ToString(),
                    EscapeCsv(names[i]),
                    EscapeCsv(manufacturers[i]),
                    formIds[i].ToString(),
                    quantities[i].ToString(),
                    prices[i].ToString("F2", CultureInfo.InvariantCulture),
                    shelfLifeDays[i].ToString(),
                    byPrescription[i].ToString());
            }

            try
            {
                // UTF-8 із BOM для коректної кирилиці в Excel
                File.WriteAllLines(path, lines, new UTF8Encoding(true));
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
                return true;
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Помилка: файл не знайдено.");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: вказану папку не знайдено.");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав доступу до файлу.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Помилка введення-виведення: {e.Message}. Можливо, файл відкритий в Excel.");
            }
            return false;
        }

        // розбір рядка CSV з урахуванням лапок (без List)
        static string[] SplitCsvLine(string line, char sep)
        {
            string[] temp = new string[line.Length + 1];
            int fieldCount = 0;
            string current = "";
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current += '"';
                        i++;
                    }
                    else if (c == '"')
                    {
                        inQuotes = false;
                    }
                    else
                    {
                        current += c;
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == sep)
                    {
                        temp[fieldCount++] = current.Trim();
                        current = "";
                    }
                    else
                    {
                        current += c;
                    }
                }
            }
            temp[fieldCount++] = current.Trim();

            string[] result = new string[fieldCount];
            for (int i = 0; i < fieldCount; i++)
            {
                result[i] = temp[i];
            }
            return result;
        }

        // розбір логічного поля (так/ні або true/false)
        static bool TryParseCsvBool(string text, out bool value)
        {
            string clean = (text ?? "").Trim().ToLower();
            if (clean == "так" || clean == "true")
            {
                value = true;
                return true;
            }
            if (clean == "ні" || clean == "false")
            {
                value = false;
                return true;
            }
            value = false;
            return false;
        }

        // меню імпорту CSV
        static void ImportCsvMenu()
        {
            if (!RequireAdmin()) return;
            Console.WriteLine("1 — додати до наявних записів");
            Console.WriteLine("2 — замінити все сховище");
            bool replaceAll = ReadInt("Режим імпорту (1-2): ", 1, 2) == 2;

            Console.Write("Ім'я CSV-файлу [records.csv]: ");
            string fileName = (Console.ReadLine() ?? "").Trim();
            if (fileName.Length == 0) fileName = "records.csv";

            string path = Path.IsPathRooted(fileName) ? fileName : PathTo(fileName);
            ImportCsv(path, replaceAll);
        }

        // імпорт записів із CSV зі звітом про відкинуті рядки
        static void ImportCsv(string path, bool replaceAll)
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine("Помилка: файл не знайдено.");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка: вказану папку не знайдено.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка: немає прав доступу до файлу.");
                return;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Помилка введення-виведення: {e.Message}. Можливо, файл відкритий в Excel.");
                return;
            }

            // очищення сховища лише після успішного читання файлу
            if (replaceAll)
            {
                count = 0;
                nextId = 1;
                hasUnsavedChanges = true;
            }

            char sep = CsvSeparator[0];
            string[] errors = new string[lines.Length];
            int totalRows = 0;
            int accepted = 0;
            int rejected = 0;
            int overflowCount = 0;
            bool headerChecked = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0) continue;

                string[] parts = SplitCsvLine(lines[i], sep);

                // пропуск заголовка, якщо перше поле першого рядка — не число
                if (!headerChecked)
                {
                    headerChecked = true;
                    if (parts.Length > 0 && !int.TryParse(parts[0], out _))
                    {
                        continue;
                    }
                }

                totalRows++;

                if (parts.Length != 8)
                {
                    errors[rejected++] = $"рядок {i + 1}: полів {parts.Length} замість 8";
                    continue;
                }

                if (!int.TryParse(parts[0], out int id))
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[0]}» не є цілим числом (код)";
                    continue;
                }
                string name = Normalize(parts[1]);
                string manufacturer = Normalize(parts[2]);
                if (name.Length == 0 || manufacturer.Length == 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: порожня назва або виробник";
                    continue;
                }
                if (!int.TryParse(parts[3], out int formId) || formId < 1)
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[3]}» некоректний код форми";
                    continue;
                }
                if (!int.TryParse(parts[4], out int quantity) || quantity < 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[4]}» некоректна кількість";
                    continue;
                }
                if (!double.TryParse(parts[5].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double price) || price <= 0)
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[5]}» некоректна ціна";
                    continue;
                }
                if (!int.TryParse(parts[6], out int shelfLife) || shelfLife < 1)
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[6]}» некоректний термін придатності";
                    continue;
                }
                if (!TryParseCsvBool(parts[7], out bool prescription))
                {
                    errors[rejected++] = $"рядок {i + 1}: «{parts[7]}» некоректне значення рецептурності";
                    continue;
                }

                if (count == Capacity)
                {
                    overflowCount++;
                    continue;
                }

                // у режимі додавання видаємо новий унікальний код
                int assignedId = replaceAll ? id : nextId;
                ids[count] = assignedId;
                names[count] = name;
                manufacturers[count] = manufacturer;
                formIds[count] = formId;
                quantities[count] = quantity;
                prices[count] = price;
                shelfLifeDays[count] = shelfLife;
                byPrescription[count] = prescription;
                count++;
                if (assignedId >= nextId) nextId = assignedId + 1;
                accepted++;
                hasUnsavedChanges = true;
            }

            Console.WriteLine($"Прочитано рядків: {totalRows}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");
            for (int i = 0; i < rejected; i++)
            {
                Console.WriteLine($"  {errors[i]}");
            }
            if (overflowCount > 0)
            {
                Console.WriteLine($"Лишилося поза межами сховища: {overflowCount}.");
            }
        }

        static void ShowAllMedicines()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            PrintTableHeader();

            for (int i = 0; i < count; i++)
            {
                PrintMedicineRow(i);
            }

            int expiringSoon = CountExpiringSoon(shelfLifeDays, count);
            Console.WriteLine($"\nЗаписів: {count}.");
            Console.WriteLine($"Термін придатності спливає за 30 днів: {expiringSoon}.");
        }

        static void PrintTableHeader()
        {
            Console.WriteLine($"{"№",4}  {"Назва",-20}  {"Виробник",-18}  {"Форма",-12}{"К-сть",7}{"Ціна",10}{"Днів",7}{"Рецепт",8}");
            PrintLine(92);
        }

        static void PrintMedicineRow(int index)
        {
            string mark = byPrescription[index] ? "так" : "ні";
            Console.WriteLine($"{ids[index],4}  {Fit(names[index], 20)}  {Fit(manufacturers[index], 18)}  {Fit(FormName(formIds[index]), 12)}{quantities[index],7}{prices[index],10:F2}{shelfLifeDays[index],7}{mark,8}");
        }

        // індекс за кодом (-1)
        static int FindIndexById(int[] recordIds, int recordCount, int id)
        {
            for (int i = 0; i < recordCount; i++)
            {
                if (recordIds[i] == id)
                {
                    return i;
                }
            }

            return -1;
        }

        static void SearchMedicines()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            Console.WriteLine("1 — пошук за текстом");
            Console.WriteLine("2 — пошук за діапазоном ціни");
            int mode = ReadInt("Спосіб пошуку (1-2): ", 1, 2);
            Console.WriteLine();

            if (mode == 1)
            {
                SearchByText();
            }
            else
            {
                SearchByPriceRange();
            }
        }

        // перевірка збігу: будь-де або з початку
        static bool MatchesText(string value, string query, bool startsWithOnly)
        {
            if (startsWithOnly)
            {
                return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
            }
            return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // пошук за всіма текстовими полями без регістру
        static void SearchByText()
        {
            Console.WriteLine("1 — шукати будь-де в рядку");
            Console.WriteLine("2 — тільки з початку значення");
            bool startsWithOnly = ReadInt("Режим пошуку (1-2): ", 1, 2) == 2;

            Console.Write("Запит для пошуку: ");
            string query = Normalize(Console.ReadLine());
            Console.WriteLine();

            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати.");
                return;
            }

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                string formName = FormName(formIds[i]);
                string matchedFields = "";

                if (MatchesText(names[i], query, startsWithOnly))
                {
                    matchedFields = "назва";
                }
                if (MatchesText(manufacturers[i], query, startsWithOnly))
                {
                    matchedFields = matchedFields.Length > 0 ? matchedFields + ", виробник" : "виробник";
                }
                if (MatchesText(formName, query, startsWithOnly))
                {
                    matchedFields = matchedFields.Length > 0 ? matchedFields + ", форма" : "форма";
                }

                if (matchedFields.Length > 0)
                {
                    if (found == 0)
                    {
                        Console.WriteLine($"{"№",4}  {"Назва",-20}  {"Виробник",-18}  {"Форма",-12}{"Ціна",10}  Збіг");
                        PrintLine(82);
                    }
                    Console.WriteLine($"{ids[i],4}  {Fit(names[i], 20)}  {Fit(manufacturers[i], 18)}  {Fit(formName, 12)}{prices[i],10:F2}  {matchedFields}");
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
                return;
            }

            Console.WriteLine($"\nЗнайдено записів: {found}.");
        }

        // пошук за ціною
        static void SearchByPriceRange()
        {
            double from = ReadDouble("Ціна від, грн: ", 0.01, 100000);
            double to = ReadDouble("Ціна до, грн: ", 0.01, 100000);

            if (from > to)
            {
                Console.WriteLine("Помилка: нижня межа не може бути більшою за верхню.");
                return;
            }

            Console.WriteLine();

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (prices[i] >= from && prices[i] <= to)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintMedicineRow(i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Записів у вказаному діапазоні не знайдено.");
                return;
            }

            Console.WriteLine($"\nЗнайдено записів: {found}.");
        }

        // зміна запису
        static void EditMedicine()
        {
            if (!RequireAdmin()) return;
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер запису для зміни: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);

            if (index == -1)
            {
                Console.WriteLine($"Запису №{id} немає.");
                return;
            }

            Console.WriteLine("Порожній Enter лишає поточне значення без змін.");

            // код не змінюється
            string name = ReadNameOrKeep("Назва", names[index]);
            string manufacturer = ReadNameOrKeep("Виробник", manufacturers[index]);
            int formId = ReadActiveFormIdOrKeep(formIds[index]);
            int quantity = ReadIntOrKeep("Кількість", quantities[index], 0, 100000);
            double price = ReadDoubleOrKeep("Ціна, грн", prices[index], 0.01, 100000);
            int shelfLife = ReadIntOrKeep("Термін придатності, днів", shelfLifeDays[index], 1, 3650);
            bool prescription = ReadBoolOrKeep("За рецептом (так/ні)", byPrescription[index]);

            names[index] = name;
            manufacturers[index] = manufacturer;
            formIds[index] = formId;
            quantities[index] = quantity;
            prices[index] = price;
            shelfLifeDays[index] = shelfLife;
            byPrescription[index] = prescription;
            hasUnsavedChanges = true;

            Console.WriteLine($"Запис №{id} оновлено.");
        }

        // видалення зі зсувом
        static void DeleteMedicine(ref int recordCount)
        {
            if (!RequireAdmin()) return;
            if (recordCount == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер запису для видалення: ", 1, int.MaxValue);
            int index = FindIndexById(ids, recordCount, id);

            if (index == -1)
            {
                Console.WriteLine($"Запису №{id} немає.");
                return;
            }

            Console.Write($"Видалити запис №{id} ({names[index]})? (так/ні): ");
            if ((Console.ReadLine() ?? "").Trim().ToLower() != "так")
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // зсув вліво
            for (int i = index; i < recordCount - 1; i++)
            {
                ids[i] = ids[i + 1];
                names[i] = names[i + 1];
                manufacturers[i] = manufacturers[i + 1];
                formIds[i] = formIds[i + 1];
                quantities[i] = quantities[i + 1];
                prices[i] = prices[i + 1];
                shelfLifeDays[i] = shelfLifeDays[i + 1];
                byPrescription[i] = byPrescription[i + 1];
            }

            recordCount--;
            hasUnsavedChanges = true;
            Console.WriteLine($"Запис №{id} видалено. Лишилося записів: {recordCount}.");
        }

        // 2D-сітка: форми x рецептурність (кількість або сума цін)
        static double[,] BuildPivotGrid(bool sumByPrice)
        {
            double[,] grid = new double[formRefCount, 2];

            for (int k = 0; k < count; k++)
            {
                int row = FormIndexById(formIds[k]);
                int col = byPrescription[k] ? 1 : 0;

                if (row >= 0)
                {
                    grid[row, col] += sumByPrice ? prices[k] : 1;
                }
            }

            return grid;
        }

        // вивід зведеної таблиці з підсумками по краях
        static void ShowPivotTable()
        {
            if (formRefCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine("1 — кількість записів");
            Console.WriteLine("2 — сума цін, грн");
            int mode = ReadInt("Режим зведеної таблиці (1-2): ", 1, 2);
            Console.WriteLine();

            bool sumByPrice = mode == 2;
            double[,] grid = BuildPivotGrid(sumByPrice);
            PrintPivotTable(grid, sumByPrice);
        }

        // друк 2D-сітки, підсумків і перевірки рівності
        static void PrintPivotTable(double[,] grid, bool sumByPrice)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            string fmt = sumByPrice ? "F2" : "F0";

            Console.WriteLine(sumByPrice
                ? "Зведена таблиця: сума цін, грн"
                : "Зведена таблиця: кількість записів");
            Console.WriteLine($"{"Форма випуску",-16}{"Без рецепта",14}{"За рецептом",14}{"Разом",12}");
            PrintLine(56);

            double[] colTotals = new double[cols];
            double grandTotal = 0;

            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0; // свій для кожного рядка
                Console.Write(Fit(formRefNames[i], 16));
                for (int j = 0; j < cols; j++)
                {
                    double val = grid[i, j];
                    Console.Write($"{val.ToString(fmt),14}");
                    rowTotal += val;
                    colTotals[j] += val;
                }
                Console.WriteLine($"{rowTotal.ToString(fmt),12}");
                grandTotal += rowTotal;
            }

            PrintLine(56);
            Console.Write($"{"Разом",-16}");
            double colSum = 0;
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{colTotals[j].ToString(fmt),14}");
                colSum += colTotals[j];
            }
            Console.WriteLine($"{grandTotal.ToString(fmt),12}");

            bool match = Math.Abs(grandTotal - colSum) < 1e-6;
            Console.WriteLine($"\nПеревірка: сума рядків = {grandTotal.ToString(fmt)}, сума стовпців = {colSum.ToString(fmt)} ({(match ? "збігаються" : "розбіжність")}).");
        }

        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє. Немає даних для підсумків.");
                return;
            }

            CalculateSummary(
                ids,
                prices,
                shelfLifeDays,
                count,
                out int expiringSoon,
                out double minPrice,
                out int minPriceId,
                out double maxPrice,
                out int maxPriceId,
                out double avgPrice);

            Console.WriteLine("Підсумки сховища");
            PrintLine(46);
            Console.WriteLine($"Кількість записів: {count}");
            Console.WriteLine($"Термін придатності спливає за 30 днів: {expiringSoon}");
            Console.WriteLine($"Максимальна ціна: {maxPrice:F2} грн (запис №{maxPriceId})");
            Console.WriteLine($"Мінімальна ціна:  {minPrice:F2} грн (запис №{minPriceId})");
            Console.WriteLine($"Середня ціна:     {avgPrice:F2} грн");
        }

        // підсумки за 1 прохід
        static void CalculateSummary(
            int[] recordIds,
            double[] itemPrices,
            int[] shelfLife,
            int recordCount,
            out int expiringSoon,
            out double minPrice,
            out int minPriceId,
            out double maxPrice,
            out int maxPriceId,
            out double avgPrice)
        {
            expiringSoon = 0;
            if (recordCount <= 0)
            {
                minPrice = 0;
                minPriceId = 0;
                maxPrice = 0;
                maxPriceId = 0;
                avgPrice = 0;
                return;
            }

            // старт із [0]
            minPrice = itemPrices[0];
            minPriceId = recordIds[0];
            maxPrice = itemPrices[0];
            maxPriceId = recordIds[0];
            double sum = 0;

            for (int i = 0; i < recordCount; i++)
            {
                if (shelfLife[i] <= 30)
                {
                    expiringSoon++;
                }

                double price = itemPrices[i];
                sum += price;

                if (price < minPrice)
                {
                    minPrice = price;
                    minPriceId = recordIds[i];
                }
                if (price > maxPrice)
                {
                    maxPrice = price;
                    maxPriceId = recordIds[i];
                }
            }

            avgPrice = sum / recordCount;
        }

        // термін <= 30 днів
        static int CountExpiringSoon(int[] shelfLife, int recordCount)
        {
            if (recordCount <= 0)
            {
                return 0;
            }

            int result = 0;
            for (int i = 0; i < recordCount; i++)
            {
                if (shelfLife[i] <= 30)
                {
                    result++;
                }
            }
            return result;
        }

        static void AddMedicine()
        {
            if (!RequireAdmin()) return;
            // перевірка переповнення
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            if (!HasActiveForms())
            {
                Console.WriteLine("У довіднику немає активних форм випуску. Спочатку додайте форму.");
                return;
            }

            // збір у локальні змінні
            string name = ReadName("Назва: ");
            string manufacturer = ReadName("Виробник: ");
            int formId = ReadActiveFormId();
            int quantity = ReadInt("Кількість: ", 0, 100000);
            double price = ReadDouble("Ціна, грн: ", 0.01, 100000);
            int shelfLife = ReadInt("Термін придатності, днів: ", 1, 3650);
            bool prescription = ReadBool("За рецептом (так/ні): ");

            // запис в усі масиви
            ids[count] = nextId;
            names[count] = name;
            manufacturers[count] = manufacturer;
            formIds[count] = formId;
            quantities[count] = quantity;
            prices[count] = price;
            shelfLifeDays[count] = shelfLife;
            byPrescription[count] = prescription;

            count++;
            nextId++;
            hasUnsavedChanges = true;

            Console.WriteLine($"Додано лікарський засіб №{ids[count - 1]}.");
        }

        static void FillSampleData()
        {
            if (!RequireAdmin()) return;
            // заповнюємо довідник, якщо порожній
            if (formRefCount == 0)
            {
                string[] sampleForms = { "Таблетки", "Капсули", "Сироп", "Краплі", "Мазь", "Порошок" };
                for (int i = 0; i < sampleForms.Length; i++)
                {
                    formRefIds[formRefCount] = nextFormRefId;
                    formRefNames[formRefCount] = sampleForms[i];
                    formRefActive[formRefCount] = true;
                    formRefCount++;
                    nextFormRefId++;
                }
            }

            string[] sampleNames = { "Парацетамол", "Ібупрофен", "Амоксицилін", "Лоратадин", "Амброксол", "Диклофенак" };
            string[] sampleManufacturers = { "Дарниця", "Фармак", "Артеріум", "Дарниця", "Борщагівський ХФЗ", "Фармак" };
            int[] sampleFormIds = { 1, 2, 2, 1, 3, 5 };
            int[] sampleQuantities = { 45, 30, 12, 25, 18, 9 };
            double[] samplePrices = { 42.50, 96.00, 185.40, 68.20, 112.00, 134.80 };
            int[] sampleShelfLife = { 180, 25, 14, 320, 30, 240 };
            bool[] samplePrescription = { false, false, true, false, false, true };

            int added = 0;
            for (int i = 0; i < sampleNames.Length; i++)
            {
                if (count == Capacity)
                {
                    Console.WriteLine("Сховище заповнене, додано не всі тестові записи.");
                    break;
                }

                ids[count] = nextId;
                names[count] = sampleNames[i];
                manufacturers[count] = sampleManufacturers[i];
                formIds[count] = sampleFormIds[i];
                quantities[count] = sampleQuantities[i];
                prices[count] = samplePrices[i];
                shelfLifeDays[count] = sampleShelfLife[i];
                byPrescription[count] = samplePrescription[i];

                count++;
                nextId++;
                added++;
            }

            hasUnsavedChanges = true;
            Console.WriteLine($"Додано тестових записів: {added}.");
        }

        // підменю довідника форм
        static void ManageForms()
        {
            if (!RequireAdmin()) return;
            Console.WriteLine("=== Довідник форм випуску ===");
            Console.WriteLine("1 — показати всі форми");
            Console.WriteLine("2 — додати форму");
            Console.WriteLine("3 — вимкнути форму");
            int action = ReadInt("Ваш вибір (1-3): ", 1, 3);
            Console.WriteLine();

            if (action == 1) ShowAllForms();
            else if (action == 2) AddForm();
            else DisableForm();
        }

        // перегляд усіх позицій довідника
        static void ShowAllForms()
        {
            if (formRefCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            Console.WriteLine($"{"№",4}  {"Форма випуску",-20}{"Активна",9}");
            PrintLine(35);

            for (int i = 0; i < formRefCount; i++)
            {
                string activeMark = formRefActive[i] ? "так" : "ні";
                Console.WriteLine($"{formRefIds[i],4}  {Fit(formRefNames[i], 20)}{activeMark,9}");
            }

            Console.WriteLine($"\nПозицій у довіднику: {formRefCount}.");
        }

        // додавання позиції з унікальною назвою
        static void AddForm()
        {
            if (formRefCount == FormCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadName("Назва форми випуску: ");

            for (int i = 0; i < formRefCount; i++)
            {
                if (string.Equals(formRefNames[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine("Така форма випуску вже є.");
                    return;
                }
            }

            formRefIds[formRefCount] = nextFormRefId;
            formRefNames[formRefCount] = name;
            formRefActive[formRefCount] = true;

            formRefCount++;
            nextFormRefId++;
            hasUnsavedChanges = true;

            Console.WriteLine($"Додано форму №{formRefIds[formRefCount - 1]} ({name}).");
        }

        // вимкнення позиції без видалення
        static void DisableForm()
        {
            if (formRefCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }

            ShowAllForms();
            Console.WriteLine();

            int id = ReadInt("Код форми для вимкнення: ", 1, int.MaxValue);
            int index = FormIndexById(id);

            if (index == -1)
            {
                Console.WriteLine($"Форми №{id} немає.");
                return;
            }

            if (!formRefActive[index])
            {
                Console.WriteLine($"Форма «{formRefNames[index]}» вже вимкнена.");
                return;
            }

            formRefActive[index] = false;
            hasUnsavedChanges = true;
            Console.WriteLine($"Форму №{id} ({formRefNames[index]}) вимкнено.");
        }

        // індекс форми за кодом (-1)
        static int FormIndexById(int id)
        {
            for (int i = 0; i < formRefCount; i++)
            {
                if (formRefIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // назва форми за кодом
        static string FormName(int id)
        {
            int index = FormIndexById(id);
            if (index >= 0)
            {
                return formRefNames[index];
            }
            return "(невідома)";
        }

        // чи є хоча б одна активна форма
        static bool HasActiveForms()
        {
            for (int i = 0; i < formRefCount; i++)
            {
                if (formRefActive[i])
                {
                    return true;
                }
            }
            return false;
        }

        // вивід активних форм
        static void PrintActiveForms()
        {
            Console.WriteLine("Доступні форми випуску:");
            for (int i = 0; i < formRefCount; i++)
            {
                if (formRefActive[i])
                {
                    Console.WriteLine($"  {formRefIds[i]} — {formRefNames[i]}");
                }
            }
        }

        // вибір активної форми з перевіркою
        static int ReadActiveFormId()
        {
            PrintActiveForms();
            while (true)
            {
                int id = ReadInt("Код форми випуску: ", 1, int.MaxValue);
                int index = FormIndexById(id);

                if (index == -1)
                {
                    Console.WriteLine("Помилка: форми з таким кодом немає.");
                    continue;
                }
                if (!formRefActive[index])
                {
                    Console.WriteLine("Помилка: цю форму вимкнено.");
                    continue;
                }
                return id;
            }
        }

        // зміна форми або Enter
        static int ReadActiveFormIdOrKeep(int currentId)
        {
            if (HasActiveForms())
            {
                PrintActiveForms();
            }

            while (true)
            {
                Console.Write($"Код форми випуску [{currentId} — {FormName(currentId)}]: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    return currentId;
                }
                if (!int.TryParse(text, out int id))
                {
                    Console.WriteLine("Помилка: це не ціле число. Спробуйте ще раз.");
                    continue;
                }
                int index = FormIndexById(id);
                if (index == -1)
                {
                    Console.WriteLine("Помилка: форми з таким кодом немає.");
                    continue;
                }
                if (!formRefActive[index])
                {
                    Console.WriteLine("Помилка: цю форму вимкнено.");
                    continue;
                }
                return id;
            }
        }

        static void PrintLine(int width)
        {
            Console.WriteLine(new string('-', width));
        }

        // краї й подвійні пробіли
        static string Normalize(string input)
        {
            if (input == null)
            {
                return "";
            }

            string result = input.Trim();
            while (result.Contains("  "))
            {
                result = result.Replace("  ", " ");
            }
            return result;
        }

        // обрізання або доповнення до ширини
        static string Fit(string value, int width)
        {
            if (value == null)
            {
                value = "";
            }
            if (value.Length <= width)
            {
                return value.PadRight(width);
            }
            return value.Substring(0, width - 1) + "…";
        }

        // літери, пробіл, дефіс, апостроф (>= 2)
        static bool LooksLikeName(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }

            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetter(c))
                {
                    letters++;
                    continue;
                }
                if (c != ' ' && c != '-' && c != '\'')
                {
                    return false;
                }
            }
            return letters >= 2;
        }

        // нормалізована назва за змістом
        static string ReadName(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());

                if (value.Length == 0)
                {
                    Console.WriteLine("Помилка: рядок не може бути порожнім. Спробуйте ще раз.");
                    continue;
                }
                if (!LooksLikeName(value))
                {
                    Console.WriteLine("Помилка: потрібні лише літери, пробіл, дефіс або апостроф (мінімум 2 літери).");
                    continue;
                }
                return value;
            }
        }

        // зміна назви або Enter
        static string ReadNameOrKeep(string label, string current)
        {
            while (true)
            {
                Console.Write($"{label} [{current}]: ");
                string value = Normalize(Console.ReadLine());

                if (value.Length == 0)
                {
                    return current;
                }
                if (!LooksLikeName(value))
                {
                    Console.WriteLine("Помилка: потрібні лише літери, пробіл, дефіс або апостроф (мінімум 2 літери).");
                    continue;
                }
                return value;
            }
        }

        // непорожній рядок
        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Normalize(Console.ReadLine());

                if (text.Length == 0)
                {
                    Console.WriteLine("Помилка: рядок не може бути порожнім. Спробуйте ще раз.");
                    continue;
                }
                return text;
            }
        }

        // так або ні
        static bool ReadBool(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text == "так")
                {
                    return true;
                }
                if (text == "ні")
                {
                    return false;
                }
                Console.WriteLine("Помилка: введіть \"так\" або \"ні\". Спробуйте ще раз.");
            }
        }

        // дійсне в межах
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                // кома або крапка
                if (!double.TryParse((text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: це не число. Спробуйте ще раз.");
                    continue;
                }
                if (double.IsNaN(value) || value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}. Спробуйте ще раз.");
                    continue;
                }
                return value;
            }
        }

        // ціле в межах
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: це не ціле число. Спробуйте ще раз.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}. Спробуйте ще раз.");
                    continue;
                }
                return value;
            }
        }

        // текст або Enter
        static string ReadTextOrKeep(string label, string current)
        {
            Console.Write($"{label} [{current}]: ");
            string text = Normalize(Console.ReadLine());
            return text.Length > 0 ? text : current;
        }

        // ціле або Enter
        static int ReadIntOrKeep(string label, int current, int min, int max)
        {
            while (true)
            {
                Console.Write($"{label} [{current}]: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    return current;
                }
                if (!int.TryParse(text, out int value))
                {
                    Console.WriteLine("Помилка: це не ціле число. Спробуйте ще раз.");
                    continue;
                }
                if (value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}. Спробуйте ще раз.");
                    continue;
                }
                return value;
            }
        }

        // дійсне або Enter
        static double ReadDoubleOrKeep(string label, double current, double min, double max)
        {
            while (true)
            {
                Console.Write($"{label} [{current:F2}]: ");
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    return current;
                }
                if (!double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: це не число. Спробуйте ще раз.");
                    continue;
                }
                if (double.IsNaN(value) || value < min || value > max)
                {
                    Console.WriteLine($"Помилка: число має бути від {min} до {max}. Спробуйте ще раз.");
                    continue;
                }
                return value;
            }
        }

        // так/ні або Enter
        static bool ReadBoolOrKeep(string label, bool current)
        {
            string currentMark = current ? "так" : "ні";
            while (true)
            {
                Console.Write($"{label} [{currentMark}]: ");
                string text = (Console.ReadLine() ?? "").Trim().ToLower();

                if (text.Length == 0)
                {
                    return current;
                }
                if (text == "так")
                {
                    return true;
                }
                if (text == "ні")
                {
                    return false;
                }
                Console.WriteLine("Помилка: введіть \"так\" або \"ні\". Спробуйте ще раз.");
            }
        }

        // логін 3-20 символів без пробілів
        static string ReadLogin(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length < 3 || text.Length > 20 || text.Contains(" "))
                {
                    Console.WriteLine("Помилка: логін має містити 3–20 символів без пробілів.");
                    continue;
                }
                return text;
            }
        }

        // введення пароля із зірочками
        static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string password = "";

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return password;
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (password.Length > 0)
                    {
                        password = password.Substring(0, password.Length - 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
            }
        }
    }
}

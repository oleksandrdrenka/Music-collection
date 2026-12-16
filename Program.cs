using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MusicCollection
{
    internal class Program
    {
        const int Capacity = 100;
        const int GenreCapacity = 20;
        const int UserCapacity = 20;
        const int MaxGenreNameLength = 14;
        const int MaxTextLength = 60;
        const int MinPasswordLength = 4;
        const int MaxCsvFields = 20;
        const int MaxReportLines = 15;
        const int TableWidth = 117;
        const int RowLabelWidth = 16;
        const int CellWidth = 11;
        const char Separator = ';';
        const string CsvFile = "records.csv";
        const string RoleAdmin = "адміністратор";
        const string RoleUser = "користувач";
        const string RecordsFile = "records.txt";
        const string GenresFile = "genres.txt";
        const string UsersFile = "users.txt";

        static int[] ids = new int[Capacity];
        static string[] artists = new string[Capacity];
        static string[] titles = new string[Capacity];
        static string[] albums = new string[Capacity];
        static int[] years = new int[Capacity];
        static int[] durations = new int[Capacity];
        static int[] genreIds = new int[Capacity];
        static int[] plays = new int[Capacity];
        static int count = 0;
        static int nextId = 1;

        static int[] genreCodes = new int[GenreCapacity];
        static string[] genreNames = new string[GenreCapacity];
        static bool[] genreActive = new bool[GenreCapacity];
        static int genreCount = 0;
        static int nextGenreCode = 1;

        static int[] userIds = new int[UserCapacity];
        static string[] logins = new string[UserCapacity];
        static int[] hashes = new int[UserCapacity];
        static string[] fullNames = new string[UserCapacity];
        static string[] roles = new string[UserCapacity];
        static bool[] userActive = new bool[UserCapacity];
        static int userCount = 0;
        static int nextUserId = 1;

        static int currentUser = -1;
        static bool unsavedChanges = false;
        static string[] decadeLabels = { "до 1960", "1960-ті", "1970-ті", "1980-ті", "1990-ті", "2000-ті", "2010-ті", "2020-ті" };

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            ShowDataPaths();
            Console.WriteLine();
            LoadAll(true);
            Pause();
            bool running = true;
            while (running)
            {
                if (currentUser == -1)
                {
                    running = RunStartScreen();
                }
                else
                {
                    RunSession();
                }
            }
            AskToSaveOnExit();
            Console.WriteLine("Роботу завершено. До побачення!");
        }

        static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        static void ShowDataPaths()
        {
            Console.WriteLine("Файли даних:");
            Console.WriteLine($"  записи:       {PathTo(RecordsFile)}");
            Console.WriteLine($"  жанри:        {PathTo(GenresFile)}");
            Console.WriteLine($"  користувачі:  {PathTo(UsersFile)}");
        }

        static string Num(int value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        static bool TryParseInt(string text, out int value)
        {
            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        static bool IsYes(string answer)
        {
            return answer != null && answer.Trim().ToLower() == "так";
        }

        static bool WriteDataLines(string fileName, string[] lines, string what)
        {
            string path = PathTo(fileName);
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Збережено {what}: {lines.Length}.");
                return true;
            }
            catch (DirectoryNotFoundException e)
            {
                Console.WriteLine($"Папки для файлу {fileName} не існує: {e.Message}");
                return false;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося зберегти {fileName}: {e.Message}");
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Немає доступу до файлу {fileName}: {e.Message}");
                return false;
            }
        }

        static string RecordToLine(int i)
        {
            return Num(ids[i]) + Separator + Escape(artists[i]) + Separator + Escape(titles[i]) + Separator + Escape(albums[i]) + Separator
                 + Num(years[i]) + Separator + Num(durations[i]) + Separator + Num(genreIds[i]) + Separator + Num(plays[i]);
        }

        static string GenreToLine(int i)
        {
            return Num(genreCodes[i]) + Separator + genreNames[i] + Separator + (genreActive[i] ? "1" : "0");
        }

        static string UserToLine(int i)
        {
            return Num(userIds[i]) + Separator + logins[i] + Separator + Num(hashes[i]) + Separator + fullNames[i] + Separator
                 + roles[i] + Separator + (userActive[i] ? "1" : "0");
        }

        static bool SaveRecords()
        {
            string[] lines = new string[count];
            for (int i = 0; i < count; i++)
            {
                lines[i] = RecordToLine(i);
            }
            return WriteDataLines(RecordsFile, lines, "записів");
        }

        static bool SaveGenres()
        {
            string[] lines = new string[genreCount];
            for (int i = 0; i < genreCount; i++)
            {
                lines[i] = GenreToLine(i);
            }
            return WriteDataLines(GenresFile, lines, "жанрів");
        }

        static bool SaveUsers()
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = UserToLine(i);
            }
            return WriteDataLines(UsersFile, lines, "користувачів");
        }

        static bool SaveAll()
        {
            bool genresOk = SaveGenres();
            bool recordsOk = SaveRecords();
            bool usersOk = SaveUsers();
            bool allOk = genresOk && recordsOk && usersOk;
            if (allOk)
            {
                unsavedChanges = false;
            }
            return allOk;
        }

        static void AskToSaveOnExit()
        {
            if (!unsavedChanges)
            {
                return;
            }
            Console.Write("Є незбережені зміни. Зберегти перед виходом? (так/ні): ");
            if (!IsYes(Console.ReadLine()))
            {
                Console.WriteLine("Зміни не збережено.");
                return;
            }
            while (!SaveAll())
            {
                Console.Write("Збереження не вдалося. Спробувати ще раз? (так/ні): ");
                if (!IsYes(Console.ReadLine()))
                {
                    Console.WriteLine("Вихід без збереження.");
                    return;
                }
            }
            Console.WriteLine("Усі дані збережено.");
        }

        static bool ReadDataLines(string fileName, bool atStartup, out string[] lines)
        {
            lines = new string[0];
            string path = PathTo(fileName);
            if (!File.Exists(path))
            {
                if (atStartup)
                {
                    Console.WriteLine($"Файл {fileName} не знайдено, починаємо з порожнього сховища.");
                }
                else
                {
                    Console.WriteLine($"Файл {fileName} не знайдено: дані не змінено.");
                }
                return false;
            }
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
                return true;
            }
            catch (DirectoryNotFoundException e)
            {
                Console.WriteLine($"Папки для файлу {fileName} не існує: {e.Message}");
                return false;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати {fileName}: {e.Message}");
                return false;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Немає доступу до файлу {fileName}: {e.Message}");
                return false;
            }
        }

        static bool TryReadGenre(string line)
        {
            string[] parts = line.Split(Separator);
            if (parts.Length != 3)
            {
                return false;
            }
            if (!TryParseInt(parts[0], out int code) || code < 1 || FindGenreIndex(code) != -1)
            {
                return false;
            }
            string name = Normalize(parts[1]);
            if (CheckGenreName(name).Length != 0 || FindGenreByName(name) != -1)
            {
                return false;
            }
            if (parts[2] != "1" && parts[2] != "0")
            {
                return false;
            }
            genreCodes[genreCount] = code;
            genreNames[genreCount] = name;
            genreActive[genreCount] = parts[2] == "1";
            genreCount++;
            if (code >= nextGenreCode)
            {
                nextGenreCode = code + 1;
            }
            return true;
        }

        static bool TryReadRecord(string line)
        {
            string[] parts = new string[MaxCsvFields];
            if (!SplitCsvLine(line, parts, out int fieldCount, out _) || fieldCount != 8)
            {
                return false;
            }
            if (!TryParseInt(parts[0], out int id) || id < 1 || FindIndexById(ids, count, id) != -1)
            {
                return false;
            }
            string artist = Normalize(parts[1]);
            string title = Normalize(parts[2]);
            string album = Normalize(parts[3]);
            if (CheckText(artist).Length != 0 || CheckText(title).Length != 0 || CheckText(album).Length != 0)
            {
                return false;
            }
            if (!TryParseInt(parts[4], out int year) || year < 1900 || year > DateTime.Now.Year)
            {
                return false;
            }
            if (!TryParseInt(parts[5], out int duration) || duration < 1 || duration > 7200)
            {
                return false;
            }
            if (!TryParseInt(parts[6], out int genreId) || FindGenreIndex(genreId) == -1)
            {
                return false;
            }
            if (!TryParseInt(parts[7], out int playCount) || playCount < 0 || playCount > 1000000000)
            {
                return false;
            }
            ids[count] = id;
            artists[count] = artist;
            titles[count] = title;
            albums[count] = album;
            years[count] = year;
            durations[count] = duration;
            genreIds[count] = genreId;
            plays[count] = playCount;
            count++;
            if (id >= nextId)
            {
                nextId = id + 1;
            }
            return true;
        }

        static bool TryReadUser(string line)
        {
            string[] parts = line.Split(Separator);
            if (parts.Length != 6)
            {
                return false;
            }
            if (!TryParseInt(parts[0], out int id) || id < 1 || FindUserById(id) != -1)
            {
                return false;
            }
            string login = parts[1];
            if (CheckLogin(login).Length != 0 || FindUserByLogin(login) != -1)
            {
                return false;
            }
            if (!TryParseInt(parts[2], out int hash))
            {
                return false;
            }
            string fullName = Normalize(parts[3]);
            if (fullName.Length < 2 || fullName.Length > 40 || !LooksLikeName(fullName))
            {
                return false;
            }
            string role = parts[4];
            if (role != RoleAdmin && role != RoleUser)
            {
                return false;
            }
            if (parts[5] != "1" && parts[5] != "0")
            {
                return false;
            }
            userIds[userCount] = id;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = parts[5] == "1";
            userCount++;
            if (id >= nextUserId)
            {
                nextUserId = id + 1;
            }
            return true;
        }

        static bool LoadGenres(bool atStartup)
        {
            if (!ReadDataLines(GenresFile, atStartup, out string[] lines))
            {
                return false;
            }
            genreCount = 0;
            nextGenreCode = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (genreCount == GenreCapacity)
                {
                    Console.WriteLine("У файлі більше жанрів, ніж вміщує довідник: зайві пропущено.");
                    break;
                }
                if (!TryReadGenre(lines[i]))
                {
                    skipped++;
                }
            }
            Console.WriteLine($"Завантажено жанрів: {genreCount}. Пропущено битих рядків: {skipped}.");
            return true;
        }

        static bool LoadRecords(bool atStartup)
        {
            if (!ReadDataLines(RecordsFile, atStartup, out string[] lines))
            {
                return false;
            }
            count = 0;
            nextId = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (count == Capacity)
                {
                    Console.WriteLine("У файлі більше записів, ніж вміщує сховище: зайві пропущено.");
                    break;
                }
                if (!TryReadRecord(lines[i]))
                {
                    skipped++;
                }
            }
            Console.WriteLine($"Завантажено записів: {count}. Пропущено битих рядків: {skipped}.");
            return true;
        }

        static bool LoadUsers(bool atStartup)
        {
            if (!ReadDataLines(UsersFile, atStartup, out string[] lines))
            {
                return false;
            }
            userCount = 0;
            nextUserId = 1;
            int skipped = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                if (userCount == UserCapacity)
                {
                    Console.WriteLine("У файлі більше користувачів, ніж вміщує сховище: зайві пропущено.");
                    break;
                }
                if (!TryReadUser(lines[i]))
                {
                    skipped++;
                }
            }
            Console.WriteLine($"Завантажено користувачів: {userCount}. Пропущено битих рядків: {skipped}.");
            return true;
        }

        static int LoadAll(bool atStartup)
        {
            int currentId = -1;
            if (currentUser != -1)
            {
                currentId = userIds[currentUser];
            }
            int found = 0;
            if (LoadGenres(atStartup))
            {
                found++;
            }
            if (LoadRecords(atStartup))
            {
                found++;
            }
            if (LoadUsers(atStartup))
            {
                found++;
            }
            unsavedChanges = false;
            EnsureFirstAdmin();
            if (currentUser != -1)
            {
                currentUser = FindUserById(currentId);
                if (currentUser == -1)
                {
                    Console.WriteLine("Вашого облікового запису немає в завантажених даних: виконано вихід.");
                }
            }
            return found;
        }

        static void ExportCsv()
        {
            Console.WriteLine("=== Експорт у CSV ===");
            string path = PathTo(CsvFile);
            string[] lines = new string[count + 1];
            lines[0] = string.Join(Separator.ToString(),
                "Код", "Виконавець", "Назва", "Альбом", "Рік", "Тривалість", "Жанр", "Прослуховування");
            for (int i = 0; i < count; i++)
            {
                lines[i + 1] = string.Join(Separator.ToString(),
                    Num(ids[i]),
                    Escape(artists[i]),
                    Escape(titles[i]),
                    Escape(albums[i]),
                    Num(years[i]),
                    Num(durations[i]),
                    Escape(GenreName(genreIds[i])),
                    Num(plays[i]));
            }
            try
            {
                File.WriteAllLines(path, lines, Encoding.UTF8);
                Console.WriteLine($"Вивантажено записів: {count}");
                Console.WriteLine($"Файл: {path}");
            }
            catch (DirectoryNotFoundException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Папки для файлу не існує.");
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Не вдалося записати: {e.Message}");
                Console.WriteLine("Немає прав на запис у цю папку.");
            }
        }

        static bool TryParseImportRecord(
            string[] parts, int fieldCount,
            out int id, out string artist, out string title, out string album,
            out int year, out int duration, out int genreId, out int playCount,
            out string reason)
        {
            id = 0; artist = ""; title = ""; album = ""; year = 0; duration = 0; genreId = 0; playCount = 0;
            reason = "";
            if (fieldCount != 8)
            {
                reason = $"полів {fieldCount} замість 8";
                return false;
            }
            if (!TryParseInt(parts[0], out id) || id < 1)
            {
                reason = $"«{parts[0]}» не є номером";
                return false;
            }
            artist = Normalize(parts[1]);
            title = Normalize(parts[2]);
            album = Normalize(parts[3]);
            string textError = CheckText(artist);
            if (textError.Length != 0)
            {
                reason = $"виконавець: {textError}";
                return false;
            }
            textError = CheckText(title);
            if (textError.Length != 0)
            {
                reason = $"назва: {textError}";
                return false;
            }
            textError = CheckText(album);
            if (textError.Length != 0)
            {
                reason = $"альбом: {textError}";
                return false;
            }
            if (!TryParseInt(parts[4], out year) || year < 1900 || year > DateTime.Now.Year)
            {
                reason = $"рік «{parts[4]}» некоректний";
                return false;
            }
            if (!TryParseInt(parts[5], out duration) || duration < 1 || duration > 7200)
            {
                reason = $"тривалість «{parts[5]}» некоректна";
                return false;
            }
            string genreName = Normalize(parts[6]);
            int genreIndex = FindGenreByName(genreName);
            if (genreIndex == -1)
            {
                reason = $"жанру «{genreName}» немає в довіднику";
                return false;
            }
            genreId = genreCodes[genreIndex];
            if (!TryParseInt(parts[7], out playCount) || playCount < 0 || playCount > 1000000000)
            {
                reason = $"прослуховування «{parts[7]}» некоректні";
                return false;
            }
            return true;
        }

        static void ImportCsv()
        {
            Console.WriteLine("=== Імпорт із CSV ===");
            Console.WriteLine("Оберіть режим імпорту:");
            Console.WriteLine("1 — додати прочитане до наявних записів");
            Console.WriteLine("2 — замінити наявні записи даними з файлу");
            Console.WriteLine("0 — скасувати");
            Console.Write("Ваш вибір: ");
            string mode = Console.ReadLine();
            Console.WriteLine();
            if (mode == "0")
            {
                Console.WriteLine("Імпорт скасовано.");
                return;
            }
            if (mode != "1" && mode != "2")
            {
                ShowInvalidChoice();
                return;
            }

            string path = PathTo(CsvFile);
            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Файл {CsvFile} не знайдено.");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Папки для файлу {CsvFile} не існує.");
                return;
            }
            catch (IOException e)
            {
                Console.WriteLine($"Не вдалося прочитати {CsvFile}: {e.Message}");
                Console.WriteLine("Можливо, файл відкритий в Excel.");
                return;
            }
            catch (UnauthorizedAccessException e)
            {
                Console.WriteLine($"Немає доступу до файлу {CsvFile}: {e.Message}");
                return;
            }

            if (mode == "2")
            {
                count = 0;
                nextId = 1;
                unsavedChanges = true;
            }

            int read = 0;
            int accepted = 0;
            int rejected = 0;
            int overflow = 0;
            string[] reasons = new string[lines.Length];
            int reasonCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim().Length == 0)
                {
                    continue;
                }
                string[] parts = new string[MaxCsvFields];
                if (!SplitCsvLine(lines[i], parts, out int fieldCount, out string splitError))
                {
                    read++;
                    rejected++;
                    reasons[reasonCount] = $"рядок {i + 1}: {splitError}";
                    reasonCount++;
                    continue;
                }
                if (i == 0 && !TryParseInt(parts[0], out _))
                {
                    continue;
                }
                read++;
                if (!TryParseImportRecord(parts, fieldCount,
                        out int id, out string artist, out string title, out string album,
                        out int year, out int duration, out int genreId, out int playCount,
                        out string reason))
                {
                    rejected++;
                    reasons[reasonCount] = $"рядок {i + 1}: {reason}";
                    reasonCount++;
                    continue;
                }
                if (count == Capacity)
                {
                    overflow++;
                    rejected++;
                    reasons[reasonCount] = $"рядок {i + 1}: перевищено місткість сховища ({Capacity})";
                    reasonCount++;
                    continue;
                }
                if (FindIndexById(ids, count, id) != -1)
                {
                    rejected++;
                    reasons[reasonCount] = $"рядок {i + 1}: номер {id} уже є";
                    reasonCount++;
                    continue;
                }
                ids[count] = id;
                artists[count] = artist;
                titles[count] = title;
                albums[count] = album;
                years[count] = year;
                durations[count] = duration;
                genreIds[count] = genreId;
                plays[count] = playCount;
                count++;
                if (id >= nextId)
                {
                    nextId = id + 1;
                }
                accepted++;
                unsavedChanges = true;
            }

            Console.WriteLine($"Прочитано рядків: {read}");
            Console.WriteLine($"Прийнято: {accepted}");
            Console.WriteLine($"Відкинуто: {rejected}");
            if (overflow > 0)
            {
                Console.WriteLine($"Поза межами сховища залишилося записів: {overflow} (місткість {Capacity}).");
            }
            if (reasonCount > 0)
            {
                int shown = Math.Min(reasonCount, MaxReportLines);
                for (int i = 0; i < shown; i++)
                {
                    Console.WriteLine($"  {reasons[i]}");
                }
                if (reasonCount > shown)
                {
                    Console.WriteLine($"  ... і ще {reasonCount - shown} рядків");
                }
            }
        }

        static void ManageCsv()
        {
            Console.WriteLine("=== Обмін даними у форматі CSV ===");
            Console.WriteLine("1 — експорт у CSV");
            Console.WriteLine("2 — імпорт із CSV");
            Console.WriteLine("0 — назад");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1": ExportCsv(); break;
                case "2": ImportCsv(); break;
                case "0": break;
                default: ShowInvalidChoice(); break;
            }
        }

        static void ShowStartMenu()
        {
            Console.WriteLine("==================================================");
            Console.WriteLine("        СИСТЕМА ОБЛІКУ «МУЗИЧНА КОЛЕКЦІЯ»        ");
            Console.WriteLine("==================================================");
            Console.WriteLine("Вхід у систему");
            Console.WriteLine("1 — Увійти");
            Console.WriteLine("2 — Зареєструватися");
            Console.WriteLine("0 — Вийти з програми");
            Console.WriteLine("==================================================");
            Console.Write("Ваш вибір: ");
        }

        static bool RunStartScreen()
        {
            ShowStartMenu();
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1":
                    currentUser = Login();
                    if (currentUser != -1)
                    {
                        Console.WriteLine($"Вітаємо, {fullNames[currentUser]}! Роль: {roles[currentUser]}.");
                    }
                    Pause();
                    return true;
                case "2":
                    Register();
                    Pause();
                    return true;
                case "0":
                    return false;
                default:
                    ShowInvalidChoice();
                    Pause();
                    return true;
            }
        }

        static void RunSession()
        {
            ShowMenu();
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1": PrintTracks(); Pause(); break;
                case "2": AddTrack(); Pause(); break;
                case "3": FindTracks(); Pause(); break;
                case "4": EditTrack(); Pause(); break;
                case "5": DeleteTrack(); Pause(); break;
                case "6": ShowPivot(); Pause(); break;
                case "7":
                    if (CheckAdmin())
                    {
                        if (SaveAll())
                        {
                            Console.WriteLine("Усі дані збережено.");
                        }
                    }
                    Pause();
                    break;
                case "8":
                    if (CheckAdmin())
                    {
                        LoadAll(false);
                    }
                    Pause();
                    break;
                case "9":
                    if (CheckAdmin())
                    {
                        ManageCsv();
                    }
                    Pause();
                    break;
                case "10": FillTestData(); Pause(); break;
                case "11": ShowAbout(); Pause(); break;
                case "12": ShowSummary(); Pause(); break;
                case "13": ManageGenres(); Pause(); break;
                case "14": ExploreCodes(); Pause(); break;
                case "15": ChangePassword(); Pause(); break;
                case "0":
                    currentUser = -1;
                    Console.WriteLine("Ви вийшли з облікового запису.");
                    Pause();
                    break;
                default: ShowInvalidChoice(); Pause(); break;
            }
        }

        static bool IsAdmin()
        {
            return currentUser != -1 && roles[currentUser] == RoleAdmin;
        }

        static bool CheckAdmin()
        {
            if (IsAdmin())
            {
                return true;
            }
            Console.WriteLine("Недостатньо прав: ця дія доступна лише адміністратору.");
            return false;
        }

        static void ShowMenu()
        {
            Console.WriteLine("==================================================");
            Console.WriteLine("        СИСТЕМА ОБЛІКУ «МУЗИЧНА КОЛЕКЦІЯ»        ");
            Console.WriteLine("==================================================");
            Console.WriteLine($"Користувач: {logins[currentUser]} ({roles[currentUser]})");
            Console.WriteLine("--------------------------------------------------");
            Console.WriteLine("1 — Показати всі треки");
            if (IsAdmin())
            {
                Console.WriteLine("2 — Додати трек");
            }
            Console.WriteLine("3 — Знайти за умовою");
            if (IsAdmin())
            {
                Console.WriteLine("4 — Змінити трек");
                Console.WriteLine("5 — Видалити трек");
            }
            Console.WriteLine("6 — Зведена таблиця");
            if (IsAdmin())
            {
                Console.WriteLine("7 — Зберегти у файл");
                Console.WriteLine("8 — Завантажити з файлу");
                Console.WriteLine("9 — Експорт/імпорт CSV");
                Console.WriteLine("10 — Заповнити тестовими даними");
            }
            Console.WriteLine("11 — Про програму");
            Console.WriteLine("12 — Підсумки");
            if (IsAdmin())
            {
                Console.WriteLine("13 — Довідник жанрів");
            }
            Console.WriteLine("14 — Дослід: символи й відбитки");
            Console.WriteLine("15 — Змінити пароль");
            Console.WriteLine("0 — Вийти з облікового запису");
            Console.WriteLine("==================================================");
            Console.Write("Ваш вибір: ");
        }

        static void Pause()
        {
            Console.WriteLine();
            Console.WriteLine("Натисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        static void ShowInDevelopment()
        {
            Console.WriteLine("Поки не зроблено.");
        }

        static void ShowInvalidChoice()
        {
            Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
        }

        static void ShowAbout()
        {
            Console.WriteLine("=== Про застосунок ===");
            Console.WriteLine("Тема №7: Музична колекція");
            Console.WriteLine("Головна сутність: Трек (8 полів)");
            Console.WriteLine("1. Код (int)");
            Console.WriteLine("2. Виконавець (string)");
            Console.WriteLine("3. Назва треку (string)");
            Console.WriteLine("4. Альбом (string)");
            Console.WriteLine("5. Рік випуску (int)");
            Console.WriteLine("6. Тривалість у секундах (int)");
            Console.WriteLine("7. Код жанру (int)");
            Console.WriteLine("8. Кількість прослуховувань (int)");
            Console.WriteLine($"Місткість сховища: {Capacity}. Зайнято: {count}.");
        }

        static int PasswordHash(string password)
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }
            return hash;
        }

        static int StoreUser(string login, int hash, string fullName, string role)
        {
            userIds[userCount] = nextUserId;
            logins[userCount] = login;
            hashes[userCount] = hash;
            fullNames[userCount] = fullName;
            roles[userCount] = role;
            userActive[userCount] = true;
            userCount++;
            nextUserId++;
            unsavedChanges = true;
            return userIds[userCount - 1];
        }

        static int FindUserById(int id)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (userIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        static bool HasActiveAdmin()
        {
            for (int i = 0; i < userCount; i++)
            {
                if (roles[i] == RoleAdmin && userActive[i])
                {
                    return true;
                }
            }
            return false;
        }

        static bool EnsureFirstAdmin()
        {
            if (HasActiveAdmin())
            {
                return false;
            }
            if (FindUserByLogin("admin") != -1 || userCount == UserCapacity)
            {
                Console.WriteLine("У системі немає активного адміністратора, а логін admin зайнятий.");
                Console.WriteLine($"Видаліть файл {UsersFile}, щоб почати з початку.");
                return false;
            }
            StoreUser("admin", PasswordHash("admin1234"), "Адміністратор системи", RoleAdmin);
            Console.WriteLine("У системі не було активного адміністратора.");
            Console.WriteLine("Створено адміністратора: логін admin, пароль admin1234.");
            Console.WriteLine("Змініть пароль після входу (пункт 15).");
            return true;
        }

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

        static int FindUserByLogin(string login)
        {
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower())
                {
                    return i;
                }
            }
            return -1;
        }

        static string CheckLogin(string value)
        {
            if (value.Length < 3)
            {
                return "логін не коротший за 3 символи.";
            }
            if (value.Length > 20)
            {
                return "логін не довший за 20 символів.";
            }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetterOrDigit(c) && c != '_')
                {
                    return "логін може містити лише літери, цифри й підкреслення (без пробілів).";
                }
            }
            return "";
        }

        static string ReadLogin()
        {
            while (true)
            {
                Console.Write("Логін: ");
                string login = Normalize(Console.ReadLine());
                string error = CheckLogin(login);
                if (error.Length == 0)
                {
                    return login;
                }
                Console.WriteLine($"Помилка: {error}");
            }
        }

        static string ReadPersonName(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string name = Normalize(Console.ReadLine());
                if (name.Length < 2 || name.Length > 40)
                {
                    Console.WriteLine("Помилка: від 2 до 40 символів.");
                }
                else if (!LooksLikeName(name))
                {
                    Console.WriteLine("Помилка: лише літери, пробіли, дефіси й апострофи.");
                }
                else
                {
                    return name;
                }
            }
        }

        static bool Register()
        {
            Console.WriteLine("=== Реєстрація ===");
            if (userCount == UserCapacity)
            {
                Console.WriteLine("Більше користувачів додати не можна.");
                return false;
            }
            string login = ReadLogin();
            if (FindUserByLogin(login) != -1)
            {
                Console.WriteLine("Такий логін уже зайнятий.");
                return false;
            }
            string password = ReadPassword($"Пароль (не менше {MinPasswordLength} символів): ");
            if (password.Length < MinPasswordLength)
            {
                Console.WriteLine("Пароль закороткий.");
                return false;
            }
            string fullName = ReadPersonName("Прізвище та ім'я: ");
            StoreUser(login, PasswordHash(password), fullName, RoleUser);
            Console.WriteLine($"Користувача {login} створено з роллю «{RoleUser}». Тепер можна увійти.");
            return true;
        }

        static int Login()
        {
            Console.WriteLine("=== Вхід ===");
            Console.Write("Логін: ");
            string login = Normalize(Console.ReadLine());
            string password = ReadPassword("Пароль: ");
            int hash = PasswordHash(password);
            for (int i = 0; i < userCount; i++)
            {
                if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                {
                    return i;
                }
            }
            Console.WriteLine("Неправильний логін або пароль.");
            return -1;
        }

        static void ChangePassword()
        {
            Console.WriteLine("=== Зміна пароля ===");
            if (currentUser == -1)
            {
                Console.WriteLine("Спочатку увійдіть у систему.");
                return;
            }
            string currentPassword = ReadPassword("Поточний пароль: ");
            if (PasswordHash(currentPassword) != hashes[currentUser])
            {
                Console.WriteLine("Поточний пароль неправильний.");
                return;
            }
            string firstPassword = ReadPassword($"Новий пароль (не менше {MinPasswordLength} символів): ");
            if (firstPassword.Length < MinPasswordLength)
            {
                Console.WriteLine("Пароль закороткий.");
                return;
            }
            if (PasswordHash(firstPassword) == hashes[currentUser])
            {
                Console.WriteLine("Новий пароль збігається зі старим.");
                return;
            }
            string secondPassword = ReadPassword("Повторіть новий пароль: ");
            if (firstPassword != secondPassword)
            {
                Console.WriteLine("Паролі не збігаються. Пароль не змінено.");
                return;
            }
            hashes[currentUser] = PasswordHash(firstPassword);
            unsavedChanges = true;
            Console.WriteLine("Пароль змінено.");
        }

        static int FindGenreIndex(int code)
        {
            for (int i = 0; i < genreCount; i++)
            {
                if (genreCodes[i] == code)
                {
                    return i;
                }
            }
            return -1;
        }

        static int FindGenreByName(string name)
        {
            for (int i = 0; i < genreCount; i++)
            {
                if (genreNames[i].ToLower() == name.ToLower())
                {
                    return i;
                }
            }
            return -1;
        }

        static string GenreName(int code)
        {
            int index = FindGenreIndex(code);
            if (index == -1)
            {
                return "(невідома)";
            }
            return genreNames[index];
        }

        static int CountActiveGenres()
        {
            int active = 0;
            for (int i = 0; i < genreCount; i++)
            {
                if (genreActive[i])
                {
                    active++;
                }
            }
            return active;
        }

        static int StoreGenre(string name)
        {
            genreCodes[genreCount] = nextGenreCode;
            genreNames[genreCount] = name;
            genreActive[genreCount] = true;
            genreCount++;
            nextGenreCode++;
            unsavedChanges = true;
            return genreCodes[genreCount - 1];
        }

        static int EnsureGenre(string name)
        {
            int index = FindGenreByName(name);
            if (index != -1)
            {
                return genreCodes[index];
            }
            if (genreCount == GenreCapacity)
            {
                return -1;
            }
            return StoreGenre(name);
        }

        static string ReadGenreName()
        {
            while (true)
            {
                Console.Write("Назва жанру: ");
                string name = Normalize(Console.ReadLine());
                string error = CheckGenreName(name);
                if (error.Length == 0)
                {
                    return name;
                }
                Console.WriteLine($"Помилка: {error}");
            }
        }

        static void AddGenre()
        {
            Console.WriteLine("=== Додавання жанру ===");
            if (!CheckAdmin())
            {
                return;
            }
            if (genreCount == GenreCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }
            string name = ReadGenreName();
            if (FindGenreByName(name) != -1)
            {
                Console.WriteLine("Такий жанр уже є.");
                return;
            }
            int code = StoreGenre(name);
            Console.WriteLine($"Додано жанр «{name}» з кодом {code}.");
        }

        static void ToggleGenre()
        {
            Console.WriteLine("=== Вимкнення та увімкнення жанру ===");
            if (!CheckAdmin())
            {
                return;
            }
            if (genreCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            PrintGenres();
            Console.WriteLine();
            int code = ReadInt("Код жанру: ", 1, int.MaxValue);
            int index = FindGenreIndex(code);
            if (index == -1)
            {
                Console.WriteLine($"Жанру з кодом {code} немає.");
                return;
            }
            genreActive[index] = !genreActive[index];
            unsavedChanges = true;
            if (genreActive[index])
            {
                Console.WriteLine($"Жанр «{genreNames[index]}» увімкнено.");
            }
            else
            {
                Console.WriteLine($"Жанр «{genreNames[index]}» вимкнено.");
            }
        }

        static void PrintGenres()
        {
            Console.WriteLine("=== Довідник жанрів ===");
            if (genreCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            Console.WriteLine($"{"Код",4}  {"Назва",-16}{"Стан",-10}");
            Console.WriteLine(new string('-', 32));
            for (int i = 0; i < genreCount; i++)
            {
                string state = genreActive[i] ? "активний" : "вимкнений";
                Console.WriteLine($"{genreCodes[i],4}  {genreNames[i],-16}{state,-10}");
            }
            Console.WriteLine(new string('-', 32));
            Console.WriteLine($"Позицій: {genreCount}.");
        }

        static void PrintActiveGenres()
        {
            Console.WriteLine("Доступні жанри:");
            for (int i = 0; i < genreCount; i++)
            {
                if (genreActive[i])
                {
                    Console.WriteLine($"{genreCodes[i],4} — {genreNames[i]}");
                }
            }
        }

        static int ReadActiveGenreCode()
        {
            PrintActiveGenres();
            while (true)
            {
                Console.Write("Код жанру зі списку: ");
                if (int.TryParse(Console.ReadLine(), out int code))
                {
                    int index = FindGenreIndex(code);
                    if (index != -1 && genreActive[index])
                    {
                        return code;
                    }
                }
                Console.WriteLine("Помилка: оберіть код зі списку доступних жанрів.");
            }
        }

        static int ReadActiveGenreCodeKeep(int current)
        {
            PrintActiveGenres();
            while (true)
            {
                Console.Write($"Код жанру [{current} — {GenreName(current)}]: ");
                string input = Console.ReadLine();
                if (input == null || input.Trim().Length == 0)
                {
                    return current;
                }
                if (int.TryParse(input, out int code))
                {
                    int index = FindGenreIndex(code);
                    if (index != -1 && genreActive[index])
                    {
                        return code;
                    }
                }
                Console.WriteLine("Помилка: оберіть код зі списку доступних жанрів або натисніть Enter.");
            }
        }

        static void ManageGenres()
        {
            if (!CheckAdmin())
            {
                return;
            }
            Console.WriteLine("=== Довідник жанрів ===");
            Console.WriteLine("1 — показати всі жанри");
            Console.WriteLine("2 — додати жанр");
            Console.WriteLine("3 — вимкнути або увімкнути жанр");
            Console.WriteLine("0 — назад");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1": PrintGenres(); break;
                case "2": AddGenre(); break;
                case "3": ToggleGenre(); break;
                case "0": break;
                default: ShowInvalidChoice(); break;
            }
        }

        static int DecadeColumn(int year)
        {
            if (year < 1960)
            {
                return 0;
            }
            int column = (year - 1960) / 10 + 1;
            return Math.Min(column, decadeLabels.Length - 1);
        }

        static long[,] BuildGrid(int mode)
        {
            long[,] grid = new long[genreCount, decadeLabels.Length];
            for (int k = 0; k < count; k++)
            {
                int row = FindGenreIndex(genreIds[k]);
                if (row >= 0)
                {
                    int col = DecadeColumn(years[k]);
                    if (mode == 1)
                    {
                        grid[row, col]++;
                    }
                    else
                    {
                        grid[row, col] += plays[k];
                    }
                }
            }
            return grid;
        }

        static void PrintGrid(long[,] grid)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            int lineWidth = RowLabelWidth + (cols + 1) * CellWidth;
            long[] colTotals = new long[cols];
            long grandTotal = 0;
            Console.Write($"{"Жанр",-RowLabelWidth}");
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{decadeLabels[j],CellWidth}");
            }
            Console.WriteLine($"{"Разом",CellWidth}");
            Console.WriteLine(new string('-', lineWidth));
            for (int i = 0; i < rows; i++)
            {
                long rowTotal = 0;
                Console.Write($"{genreNames[i],-RowLabelWidth}");
                for (int j = 0; j < cols; j++)
                {
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                    Console.Write($"{grid[i, j],CellWidth}");
                }
                Console.WriteLine($"{rowTotal,CellWidth}");
                grandTotal += rowTotal;
            }
            Console.WriteLine(new string('-', lineWidth));
            long sumOfColTotals = 0;
            Console.Write($"{"Разом",-RowLabelWidth}");
            for (int j = 0; j < cols; j++)
            {
                sumOfColTotals += colTotals[j];
                Console.Write($"{colTotals[j],CellWidth}");
            }
            Console.WriteLine($"{grandTotal,CellWidth}");
            Console.WriteLine(new string('-', lineWidth));
            Console.WriteLine();
            Console.WriteLine($"Сума підсумків рядків: {grandTotal}");
            Console.WriteLine($"Сума підсумків стовпців: {sumOfColTotals}");
            if (grandTotal == sumOfColTotals)
            {
                Console.WriteLine("Перевірка пройдена: суми збіглися.");
            }
            else
            {
                Console.WriteLine("Помилка: суми не збіглися, перевірте обхід таблиці.");
            }
        }

        static void ShowPivot()
        {
            Console.WriteLine("=== Зведена таблиця: жанри за десятиліттями ===");
            if (genreCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }
            int mode = ReadInt("Режим (1 — кількість треків, 2 — сума прослуховувань): ", 1, 2);
            Console.WriteLine();
            if (mode == 1)
            {
                Console.WriteLine("У комірках: кількість треків.");
            }
            else
            {
                Console.WriteLine("У комірках: сума прослуховувань.");
            }
            long[,] grid = BuildGrid(mode);
            PrintGrid(grid);
        }

        static void StoreTrack(string artist, string title, string album, int year, int duration, int genreId, int playCount)
        {
            ids[count] = nextId;
            artists[count] = artist;
            titles[count] = title;
            albums[count] = album;
            years[count] = year;
            durations[count] = duration;
            genreIds[count] = genreId;
            plays[count] = playCount;
            count++;
            nextId++;
            unsavedChanges = true;
        }

        static void AddTrack()
        {
            Console.WriteLine("=== Додавання треку ===");
            if (!CheckAdmin())
            {
                return;
            }
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, додати трек неможливо.");
                return;
            }
            if (CountActiveGenres() == 0)
            {
                Console.WriteLine("Немає доступних жанрів. Спочатку додайте жанр у довіднику (пункт 13).");
                return;
            }
            string artist = ReadText("Виконавець: ");
            string title = ReadText("Назва треку: ");
            string album = ReadText("Альбом: ");
            int year = ReadInt($"Рік випуску (1900–{DateTime.Now.Year}): ", 1900, DateTime.Now.Year);
            int duration = ReadInt("Тривалість у секундах (1–7200): ", 1, 7200);
            int genreId = ReadActiveGenreCode();
            int playCount = ReadInt("Кількість прослуховувань (0–1000000000): ", 0, 1000000000);
            StoreTrack(artist, title, album, year, duration, genreId, playCount);
            Console.WriteLine($"Додано трек №{ids[count - 1]}.");
        }

        static void FillTestData()
        {
            Console.WriteLine("=== Заповнення тестовими даними ===");
            if (!CheckAdmin())
            {
                return;
            }
            const int testCount = 6;
            if (count + testCount > Capacity)
            {
                Console.WriteLine($"Недостатньо місця: потрібно {testCount}, вільно {Capacity - count}.");
                return;
            }
            int rock = EnsureGenre("Рок");
            int pop = EnsureGenre("Поп");
            EnsureGenre("Джаз");
            EnsureGenre("Класика");
            EnsureGenre("Електроніка");
            if (rock == -1 || pop == -1)
            {
                Console.WriteLine("Довідник заповнений, додати тестові жанри неможливо.");
                return;
            }
            StoreTrack("Queen", "Bohemian Rhapsody", "A Night at the Opera", 1975, 354, rock, 1500000);
            StoreTrack("Океан Ельзи", "Обійми", "Земля", 2013, 255, rock, 820000);
            StoreTrack("The Beatles", "Yesterday", "Help!", 1965, 125, pop, 1200000);
            StoreTrack("Pink Floyd", "Time", "The Dark Side of the Moon", 1973, 413, rock, 640000);
            StoreTrack("Imagine Dragons", "Believer", "Evolve", 2017, 204, pop, 2100000);
            StoreTrack("Radiohead", "Creep", "Pablo Honey", 1993, 238, rock, 950000);
            Console.WriteLine($"Додано {testCount} тестових треків. Зайнято: {count} із {Capacity}.");
        }

        static int FindIndexById(int[] trackIds, int trackCount, int id)
        {
            for (int i = 0; i < trackCount; i++)
            {
                if (trackIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        static void EditTrack()
        {
            Console.WriteLine("=== Зміна треку ===");
            if (!CheckAdmin())
            {
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            int id = ReadInt("Номер треку: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Треку №{id} немає.");
                return;
            }
            Console.WriteLine("Порожній Enter лишає поточне значення.");
            string artist = ReadTextKeep($"Виконавець [{artists[index]}]: ", artists[index]);
            string title = ReadTextKeep($"Назва треку [{titles[index]}]: ", titles[index]);
            string album = ReadTextKeep($"Альбом [{albums[index]}]: ", albums[index]);
            int year = ReadIntKeep($"Рік випуску [{years[index]}]: ", years[index], 1900, DateTime.Now.Year);
            int duration = ReadIntKeep($"Тривалість у секундах [{durations[index]}]: ", durations[index], 1, 7200);
            int genreId = ReadActiveGenreCodeKeep(genreIds[index]);
            int playCount = ReadIntKeep($"Кількість прослуховувань [{plays[index]}]: ", plays[index], 0, 1000000000);
            artists[index] = artist;
            titles[index] = title;
            albums[index] = album;
            years[index] = year;
            durations[index] = duration;
            genreIds[index] = genreId;
            plays[index] = playCount;
            unsavedChanges = true;
            Console.WriteLine($"Трек №{id} змінено.");
        }

        static void DeleteTrack()
        {
            Console.WriteLine("=== Видалення треку ===");
            if (!CheckAdmin())
            {
                return;
            }
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            int id = ReadInt("Номер треку: ", 1, int.MaxValue);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Треку №{id} немає.");
                return;
            }
            Console.Write($"Видалити трек №{id} ({artists[index]} — {titles[index]})? (так/ні): ");
            if (!IsYes(Console.ReadLine()))
            {
                Console.WriteLine("Скасовано.");
                return;
            }
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                artists[i] = artists[i + 1];
                titles[i] = titles[i + 1];
                albums[i] = albums[i + 1];
                years[i] = years[i + 1];
                durations[i] = durations[i + 1];
                genreIds[i] = genreIds[i + 1];
                plays[i] = plays[i + 1];
            }
            count--;
            unsavedChanges = true;
            Console.WriteLine($"Трек №{id} видалено. Лишилося записів: {count}.");
        }

        static int CalculateTotalDuration(int[] trackDurations, int trackCount)
        {
            int total = 0;
            for (int i = 0; i < trackCount; i++)
            {
                total += trackDurations[i];
            }
            return total;
        }

        static string FormatDuration(int totalSeconds)
        {
            int hours = totalSeconds / 3600;
            int minutes = totalSeconds % 3600 / 60;
            int seconds = totalSeconds % 60;
            return $"{hours} год {minutes:D2} хв {seconds:D2} с";
        }

        static void ComputeSummary(
            int[] trackIds, int[] trackDurations, int[] trackPlays, int trackCount,
            out int recordCount, out int totalDuration,
            out int maxPlays, out int maxId,
            out int minPlays, out int minId,
            out double averagePlays)
        {
            recordCount = trackCount;
            totalDuration = 0;
            maxPlays = 0;
            maxId = 0;
            minPlays = 0;
            minId = 0;
            averagePlays = 0;
            if (trackCount == 0)
            {
                return;
            }
            maxPlays = trackPlays[0];
            maxId = trackIds[0];
            minPlays = trackPlays[0];
            minId = trackIds[0];
            long playsSum = 0;
            for (int i = 0; i < trackCount; i++)
            {
                totalDuration += trackDurations[i];
                playsSum += trackPlays[i];
                if (trackPlays[i] > maxPlays)
                {
                    maxPlays = trackPlays[i];
                    maxId = trackIds[i];
                }
                if (trackPlays[i] < minPlays)
                {
                    minPlays = trackPlays[i];
                    minId = trackIds[i];
                }
            }
            averagePlays = (double)playsSum / trackCount;
        }

        static void PrintTopByPlays(int top)
        {
            int limit = Math.Min(top, count);
            bool[] taken = new bool[count];
            Console.WriteLine($"Топ за прослуховуваннями (до {top}):");
            for (int rank = 1; rank <= limit; rank++)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    if (!taken[i] && (best == -1 || plays[i] > plays[best]))
                    {
                        best = i;
                    }
                }
                taken[best] = true;
                Console.WriteLine($"{rank}. {artists[best]} — {titles[best]}: {plays[best]}");
            }
        }

        static void ShowSummary()
        {
            Console.WriteLine("=== Підсумки ===");
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє, підсумків немає.");
                return;
            }
            ComputeSummary(ids, durations, plays, count,
                out int recordCount, out int totalDuration,
                out int maxPlays, out int maxId,
                out int minPlays, out int minId,
                out double averagePlays);
            Console.WriteLine($"Кількість треків: {recordCount}");
            Console.WriteLine($"Загальна тривалість колекції: {FormatDuration(totalDuration)} ({totalDuration} с)");
            Console.WriteLine($"Найбільше прослуховувань: {maxPlays} (трек №{maxId})");
            Console.WriteLine($"Найменше прослуховувань: {minPlays} (трек №{minId})");
            Console.WriteLine($"Середня кількість прослуховувань: {averagePlays:F2}");
            Console.WriteLine();
            PrintTopByPlays(5);
        }

        static string Fit(string value, int width)
        {
            if (value.Length <= width)
            {
                return value.PadRight(width);
            }
            return value.Substring(0, width - 1) + "…";
        }

        static void PrintTableHeader()
        {
            Console.WriteLine($"{"№",4} {"Виконавець",-21} {"Назва",-25} {"Альбом",-21} {"Рік",6}{"Трив.",8}  {"Жанр",-14}{"Прослух.",12}");
            Console.WriteLine(new string('-', TableWidth));
        }

        static void PrintTrackRow(int i)
        {
            string time = $"{durations[i] / 60}:{durations[i] % 60:D2}";
            Console.WriteLine($"{ids[i],4} {Fit(artists[i], 21)} {Fit(titles[i], 25)} {Fit(albums[i], 21)} {years[i],6}{time,8}  {Fit(GenreName(genreIds[i]), 14)}{plays[i],12}");
        }

        static void PrintTracks()
        {
            Console.WriteLine("=== Усі треки ===");
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }
            PrintTableHeader();
            for (int i = 0; i < count; i++)
            {
                PrintTrackRow(i);
            }
            Console.WriteLine(new string('-', TableWidth));
            Console.WriteLine($"Записів: {count}.");
            int totalSeconds = CalculateTotalDuration(durations, count);
            Console.WriteLine($"Загальна тривалість колекції: {FormatDuration(totalSeconds)} ({totalSeconds} с).");
        }

        static void FindTracks()
        {
            Console.WriteLine("=== Пошук ===");
            Console.WriteLine("1 — за текстом (виконавець, назва, альбом, жанр)");
            Console.WriteLine("2 — за діапазоном прослуховувань");
            Console.WriteLine("0 — назад");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1": SearchByText(); break;
                case "2": SearchByRange(); break;
                case "0": break;
                default: ShowInvalidChoice(); break;
            }
        }

        static bool MatchesQuery(string value, string query, int mode)
        {
            if (mode == 1)
            {
                return value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
        }

        static string AddField(string fields, string fieldName)
        {
            if (fields.Length == 0)
            {
                return fieldName;
            }
            return fields + ", " + fieldName;
        }

        static void SearchByText()
        {
            Console.WriteLine("=== Пошук за текстовими полями ===");
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            Console.Write("Запит (виконавець, назва, альбом або жанр): ");
            string query = Normalize(Console.ReadLine());
            if (query.Length == 0)
            {
                Console.WriteLine("Нічого шукати: запит порожній.");
                return;
            }
            int mode = ReadInt("Режим (1 — будь-де в рядку, 2 — тільки з початку значення): ", 1, 2);
            Console.WriteLine();
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                string fields = "";
                if (MatchesQuery(artists[i], query, mode))
                {
                    fields = AddField(fields, "виконавець");
                }
                if (MatchesQuery(titles[i], query, mode))
                {
                    fields = AddField(fields, "назва");
                }
                if (MatchesQuery(albums[i], query, mode))
                {
                    fields = AddField(fields, "альбом");
                }
                if (MatchesQuery(GenreName(genreIds[i]), query, mode))
                {
                    fields = AddField(fields, "жанр");
                }
                if (fields.Length > 0)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintTrackRow(i);
                    Console.WriteLine($"     збіг у: {fields}");
                    found++;
                }
            }
            if (found == 0)
            {
                Console.WriteLine($"За запитом «{query}» нічого не знайдено.");
                return;
            }
            Console.WriteLine(new string('-', TableWidth));
            Console.WriteLine($"Знайдено: {found}.");
        }

        static void SearchByRange()
        {
            Console.WriteLine("=== Пошук за діапазоном прослуховувань ===");
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            int from = ReadInt("Прослуховувань від (0–1000000000): ", 0, 1000000000);
            int to = ReadInt("Прослуховувань до (0–1000000000): ", 0, 1000000000);
            if (from > to)
            {
                Console.WriteLine("Помилка: нижня межа більша за верхню.");
                return;
            }
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (plays[i] >= from && plays[i] <= to)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintTrackRow(i);
                    found++;
                }
            }
            if (found == 0)
            {
                Console.WriteLine($"Треків із прослуховуваннями від {from} до {to} не знайдено.");
                return;
            }
            Console.WriteLine(new string('-', TableWidth));
            Console.WriteLine($"Знайдено: {found}.");
        }

        static void ExploreCodes()
        {
            Console.WriteLine("=== Дослід: символи й відбитки ===");
            Console.WriteLine("1 — таблиця кодів символів і розмір у UTF-8");
            Console.WriteLine("2 — відбитки паролів: порівняння");
            Console.WriteLine("0 — назад");
            Console.Write("Ваш вибір: ");
            string choice = Console.ReadLine();
            Console.WriteLine();
            switch (choice)
            {
                case "1": ShowCharTable(); break;
                case "2": ShowHashDemo(); break;
                case "0": break;
                default: ShowInvalidChoice(); break;
            }
        }

        static void ShowCharTable()
        {
            Console.WriteLine("=== Дослід: коди символів і розмір у UTF-8 ===");
            Console.Write("Введіть рядок (до 40 символів): ");
            string text = Console.ReadLine();
            if (text == null || text.Length == 0)
            {
                Console.WriteLine("Рядок порожній.");
                return;
            }
            if (text.Length > 40)
            {
                Console.WriteLine("Рядок задовгий: не більше 40 символів.");
                return;
            }
            Console.WriteLine();
            Console.WriteLine($"{"№",3} {"Символ",-8}{"Код",9}{"Байтів UTF-8",14}");
            Console.WriteLine(new string('-', 36));
            int symbols = 0;
            int totalBytes = 0;
            int i = 0;
            while (i < text.Length)
            {
                string symbol;
                int code;
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    symbol = text.Substring(i, 2);
                    code = char.ConvertToUtf32(text[i], text[i + 1]);
                    i += 2;
                }
                else
                {
                    symbol = text[i].ToString();
                    code = (int)text[i];
                    i++;
                }
                int bytes = Encoding.UTF8.GetByteCount(symbol);
                string shown = symbol == " " ? "(пробіл)" : symbol;
                symbols++;
                totalBytes += bytes;
                Console.WriteLine($"{symbols,3} {shown,-8}{code,9}{bytes,14}");
            }
            Console.WriteLine(new string('-', 36));
            Console.WriteLine($"Символів: {symbols}.");
            Console.WriteLine($"Елементів char (Length): {text.Length}.");
            Console.WriteLine($"Байтів у UTF-8: {totalBytes}.");
            Console.WriteLine($"Перевірка (GetByteCount): {Encoding.UTF8.GetByteCount(text)}.");
        }

        static int CodeSum(string text)
        {
            int sum = 0;
            for (int i = 0; i < text.Length; i++)
            {
                sum += (int)text[i];
            }
            return sum;
        }

        static void ShowHashDemo()
        {
            Console.WriteLine("=== Дослід: відбиток пароля ===");
            Console.Write("Перший пароль: ");
            string first = Console.ReadLine() ?? "";
            Console.Write("Другий пароль: ");
            string second = Console.ReadLine() ?? "";
            int hashFirst = PasswordHash(first);
            int hashSecond = PasswordHash(second);
            int sumFirst = CodeSum(first);
            int sumSecond = CodeSum(second);
            Console.WriteLine();
            Console.WriteLine($"Відбиток першого пароля: {hashFirst}");
            Console.WriteLine($"Відбиток другого пароля: {hashSecond}");
            if (hashFirst == hashSecond)
            {
                Console.WriteLine("Відбитки збігаються.");
            }
            else
            {
                Console.WriteLine("Відбитки різні.");
            }
            Console.WriteLine();
            Console.WriteLine($"Для порівняння, проста сума кодів: {sumFirst} і {sumSecond}.");
            if (sumFirst == sumSecond)
            {
                Console.WriteLine("Суми збігаються: за сумою кодів такі паролі не відрізнити.");
            }
            else
            {
                Console.WriteLine("Суми різні.");
            }
        }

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

        static string Escape(string value)
        {
            if (value == null)
            {
                return "";
            }
            bool needQuotes = value.IndexOf(Separator) >= 0
                           || value.Contains("\"")
                           || value.Contains("\n")
                           || value.Contains("\r");
            if (!needQuotes)
            {
                return value;
            }
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        static bool SplitCsvLine(string line, string[] fields, out int fieldCount, out string error)
        {
            fieldCount = 0;
            error = "";
            int i = 0;
            while (true)
            {
                string field = "";
                if (i < line.Length && line[i] == '"')
                {
                    i++;
                    bool closed = false;
                    while (i < line.Length)
                    {
                        if (line[i] == '"')
                        {
                            if (i + 1 < line.Length && line[i + 1] == '"')
                            {
                                field += '"';
                                i += 2;
                            }
                            else
                            {
                                closed = true;
                                i++;
                                break;
                            }
                        }
                        else
                        {
                            field += line[i];
                            i++;
                        }
                    }
                    if (!closed)
                    {
                        error = "незакрита лапка";
                        return false;
                    }
                    if (i < line.Length && line[i] != Separator)
                    {
                        error = "після закритої лапки є зайві символи";
                        return false;
                    }
                }
                else
                {
                    while (i < line.Length && line[i] != Separator)
                    {
                        field += line[i];
                        i++;
                    }
                }
                if (fieldCount < fields.Length)
                {
                    fields[fieldCount] = field;
                }
                fieldCount++;
                if (i >= line.Length)
                {
                    return true;
                }
                i++;
            }
        }

        static int CountLetters(string value)
        {
            int letters = 0;
            for (int i = 0; i < value.Length; i++)
            {
                if (char.IsLetter(value[i]))
                {
                    letters++;
                }
            }
            return letters;
        }

        static bool LooksLikeName(string value)
        {
            if (value.Length < 2)
            {
                return false;
            }
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!char.IsLetter(c) && c != ' ' && c != '-' && c != '\'' && c != '’')
                {
                    return false;
                }
            }
            return CountLetters(value) >= 2;
        }

        static string CheckText(string value)
        {
            if (value.Length < 2)
            {
                return "введіть текст не коротший за 2 символи.";
            }
            if (value.Length > MaxTextLength)
            {
                return $"не більше {MaxTextLength} символів.";
            }
            if (CountLetters(value) < 1)
            {
                return "текст має містити хоча б одну літеру.";
            }
            return "";
        }

        static string CheckGenreName(string value)
        {
            if (value.Length < 2)
            {
                return "введіть назву не коротшу за 2 символи.";
            }
            if (value.Length > MaxGenreNameLength)
            {
                return $"назва не довша за {MaxGenreNameLength} символів.";
            }
            if (!LooksLikeName(value))
            {
                return "назва може містити лише літери (не менше двох), пробіли, дефіси й апострофи.";
            }
            return "";
        }

        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());
                string error = CheckText(value);
                if (error.Length == 0)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: {error}");
            }
        }

        static string ReadTextKeep(string prompt, string current)
        {
            while (true)
            {
                Console.Write(prompt);
                string value = Normalize(Console.ReadLine());
                if (value.Length == 0)
                {
                    return current;
                }
                string error = CheckText(value);
                if (error.Length == 0)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: {error} Або натисніть Enter.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max}.");
            }
        }

        static int ReadIntKeep(string prompt, int current, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                if (input == null || input.Trim().Length == 0)
                {
                    return current;
                }
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: введіть ціле число від {min} до {max} або натисніть Enter.");
            }
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                if (double.TryParse(Console.ReadLine(), out double value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: введіть число від {min} до {max}.");
            }
        }
    }
}
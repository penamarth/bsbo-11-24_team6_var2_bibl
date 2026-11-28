#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace LibraryMonolith;

public sealed class Book
{
    public string BookId { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public int Year { get; set; }
    public string Description { get; set; } = "";
}

public sealed class Mychennik
{
    public string Id { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string Status { get; set; } = "Active";
}

public sealed class Loan
{
    public string LoanId { get; set; } = "";
    public string ReaderId { get; set; } = "";
    public string InventoryNumber { get; set; } = "";
    public string BookId { get; set; } = "";
    public DateTime IssuedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}

public sealed class Reservation
{
    public string ReservationId { get; set; } = "";
    public string ReaderId { get; set; } = "";
    public string BookId { get; set; } = "";
    public string InventoryNumber { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadyUntil { get; set; }
    public string Status { get; set; } = "Waiting";
}

public sealed class LibraryState
{
    public List<Book> Books { get; set; } = new();
    public Dictionary<string, Dictionary<string, string>> Copies { get; set; } = new();
    public List<Mychennik> Readers { get; set; } = new();
    public List<Loan> Loans { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
}

internal sealed class JsonLibraryRepository
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    private readonly string _seedPath;
    private readonly string _statePath;

    public JsonLibraryRepository(string dataDirectory)
    {
        _seedPath = Path.Combine(dataDirectory, "InitialLibraryData.json");
        _statePath = Path.Combine(dataDirectory, "Monolith", "library-state.json");
    }

    public LibraryState Load()
    {
        if (File.Exists(_statePath))
            return Read<LibraryState>(_statePath);

        LibraryState initial = Read<LibraryState>(_seedPath);
        Save(initial);
        return initial;
    }

    public void Save(LibraryState state)
    {
        string? directory = Path.GetDirectoryName(_statePath);
        if (!string.IsNullOrWhiteSpace(directory)) Directory.CreateDirectory(directory);
        string temporaryPath = _statePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(state, Options));
        File.Move(temporaryPath, _statePath, true);
    }

    private static T Read<T>(string path) where T : class
    {
        if (!File.Exists(path))
            throw new FileNotFoundException($"Не найден файл данных: {path}. Скопируйте Data/InitialLibraryData.json из архива.", path);
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Options)
            ?? throw new InvalidDataException($"Не удалось прочитать JSON-файл: {path}");
    }
}

internal sealed class BookCatalog
{
    private readonly LibraryState _state;

    public BookCatalog(LibraryState state) => _state = state;

    public IEnumerable<Book> SearchBooks(string title, string author)
    {
        return _state.Books.Where(book =>
            (string.IsNullOrWhiteSpace(title) || book.Title.Contains(title, StringComparison.OrdinalIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(author) || book.Author.Contains(author, StringComparison.OrdinalIgnoreCase)));
    }

    public Book? FindBook(string bookId) =>
        _state.Books.FirstOrDefault(book => book.BookId.Equals(bookId, StringComparison.OrdinalIgnoreCase));

    public void AddBook(Book book)
    {
        book.BookId = book.BookId.Trim();
        book.Title = book.Title.Trim();
        book.Author = book.Author.Trim();
        book.Description = book.Description.Trim();
        if (string.IsNullOrWhiteSpace(book.BookId))
            throw new InvalidOperationException("ID книги обязателен.");
        if (FindBook(book.BookId) != null)
            throw new InvalidOperationException("Книга с таким ID уже существует.");
        if (string.IsNullOrWhiteSpace(book.Title) || string.IsNullOrWhiteSpace(book.Author))
            throw new InvalidOperationException("Название и автор обязательны.");
        if (book.Year < 1 || book.Year > DateTime.Now.Year)
            throw new InvalidOperationException("Год издания указан некорректно.");
        _state.Books.Add(book);
    }

    public void AddCopy(string bookId, string inventoryNumber, string location)
    {
        Book book = FindBook(bookId) ?? throw new InvalidOperationException("Книга с таким ID не найдена.");
        inventoryNumber = inventoryNumber.Trim();
        location = location.Trim();
        if (string.IsNullOrWhiteSpace(inventoryNumber))
            throw new InvalidOperationException("Инвентарный номер обязателен.");
        if (_state.Copies.Keys.Any(key => key.Equals(inventoryNumber, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Инвентарный номер уже используется.");

        _state.Copies[inventoryNumber] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["bookId"] = book.BookId,
            ["status"] = "Available",
            ["location"] = string.IsNullOrWhiteSpace(location) ? "Не указано" : location,
            ["currentReaderId"] = "",
            ["dueDate"] = "",
            ["reservedUntil"] = ""
        };
    }

    public Dictionary<string, string>? FindCopy(string inventoryNumber)
    {
        var pair = _state.Copies.FirstOrDefault(item =>
            item.Key.Equals(inventoryNumber, StringComparison.OrdinalIgnoreCase));
        return pair.Value;
    }

    public IEnumerable<KeyValuePair<string, Dictionary<string, string>>> CopiesForBook(string bookId) =>
        _state.Copies.Where(item => item.Value.GetValueOrDefault("bookId") == bookId);

    public void WriteOffCopy(string inventoryNumber)
    {
        Dictionary<string, string> copy = FindCopy(inventoryNumber)
            ?? throw new InvalidOperationException("Экземпляр с таким инвентарным номером не найден.");
        string status = copy.GetValueOrDefault("status", "");
        if (status is "OnLoan" or "Reserved")
            throw new InvalidOperationException("Нельзя списать выданный или зарезервированный экземпляр.");
        if (status == "WrittenOff")
            throw new InvalidOperationException("Экземпляр уже списан.");
        copy["status"] = "WrittenOff";
    }
}

internal sealed class ReaderRegistry
{
    private readonly LibraryState _state;
    public ReaderRegistry(LibraryState state) => _state = state;

    public Mychennik? Find(string readerId) =>
        _state.Readers.FirstOrDefault(reader => reader.Id.Equals(readerId, StringComparison.OrdinalIgnoreCase));

    public Mychennik Register(string fullName, string phone, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new InvalidOperationException("ФИО читателя обязательно.");
        string id;
        do { id = "R-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(); }
        while (Find(id) != null);

        var reader = new Mychennik { Id = id, FullName = fullName.Trim(), Phone = phone.Trim(), Email = email.Trim() };
        _state.Readers.Add(reader);
        return reader;
    }
}

internal sealed class ConsoleNotificationAdapter
{
    public void Send(string readerId, string message) => Console.WriteLine($"[Уведомление читателю {readerId}] {message}");
}

internal sealed class CirculationManager
{
    private readonly LibraryState _state;
    private readonly BookCatalog _catalog;
    private readonly ReaderRegistry _readers;
    private readonly ConsoleNotificationAdapter _notifications;

    public CirculationManager(LibraryState state, BookCatalog catalog, ReaderRegistry readers,
        ConsoleNotificationAdapter notifications)
    {
        _state = state;
        _catalog = catalog;
        _readers = readers;
        _notifications = notifications;
    }

    public Reservation Reserve(string readerId, string bookId)
    {
        ExpireReservations();
        Mychennik reader = _readers.Find(readerId) ?? throw new InvalidOperationException("Читатель не найден.");
        if (reader.Status != "Active") throw new InvalidOperationException("Читатель заблокирован.");
        Book book = _catalog.FindBook(bookId) ?? throw new InvalidOperationException("Книга не найдена.");
        if (!_catalog.CopiesForBook(bookId).Any(item => item.Value.GetValueOrDefault("status") != "WrittenOff"))
            throw new InvalidOperationException("У книги нет действующих экземпляров.");
        if (_state.Reservations.Any(item => item.ReaderId == readerId && item.BookId == bookId &&
            item.Status is "Waiting" or "ReadyForPickup"))
            throw new InvalidOperationException("У этого читателя уже есть действующая бронь на эту книгу.");

        AssignWaitingReservations(bookId);
        var available = _catalog.CopiesForBook(bookId)
            .FirstOrDefault(item => item.Value.GetValueOrDefault("status") == "Available");
        var reservation = new Reservation
        {
            ReservationId = "RS-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            ReaderId = readerId,
            BookId = bookId,
            CreatedAt = DateTime.Now,
            Status = available.Value == null ? "Waiting" : "ReadyForPickup",
            InventoryNumber = available.Value == null ? "" : available.Key,
            ReadyUntil = available.Value == null ? null : DateTime.Now.AddDays(3)
        };

        if (available.Value != null)
        {
            available.Value["status"] = "Reserved";
            available.Value["currentReaderId"] = readerId;
            available.Value["reservedUntil"] = reservation.ReadyUntil!.Value.ToString("O");
            _notifications.Send(readerId, $"Книга «{book.Title}» готова к получению до {reservation.ReadyUntil:dd.MM.yyyy}.");
        }
        _state.Reservations.Add(reservation);
        return reservation;
    }

    public Loan Issue(string readerId, string inventoryNumber, int days)
    {
        ExpireReservations();
        if (days < 1 || days > 60) throw new InvalidOperationException("Срок выдачи должен быть от 1 до 60 дней.");
        Mychennik reader = _readers.Find(readerId) ?? throw new InvalidOperationException("Читатель не найден.");
        if (reader.Status != "Active") throw new InvalidOperationException("Читатель заблокирован.");

        List<Loan> activeLoans = _state.Loans.Where(item => item.ReaderId == readerId && item.ReturnedAt == null).ToList();
        if (activeLoans.Count >= 5) throw new InvalidOperationException("Достигнут лимит в пять активных выдач.");
        if (activeLoans.Any(item => item.DueAt.Date < DateTime.Now.Date))
            throw new InvalidOperationException("У читателя есть просроченная книга.");

        Dictionary<string, string> copy = _catalog.FindCopy(inventoryNumber)
            ?? throw new InvalidOperationException("Экземпляр не найден.");
        string status = copy.GetValueOrDefault("status", "");
        if (status == "Reserved" && copy.GetValueOrDefault("currentReaderId") != readerId)
            throw new InvalidOperationException("Экземпляр зарезервирован за другим читателем.");
        if (status is not ("Available" or "Reserved"))
            throw new InvalidOperationException("Экземпляр недоступен для выдачи.");

        string bookId = copy.GetValueOrDefault("bookId", "");
        DateTime now = DateTime.Now;
        var loan = new Loan
        {
            LoanId = "L-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            ReaderId = readerId,
            InventoryNumber = inventoryNumber,
            BookId = bookId,
            IssuedAt = now,
            DueAt = now.AddDays(days)
        };
        copy["status"] = "OnLoan";
        copy["currentReaderId"] = readerId;
        copy["dueDate"] = loan.DueAt.ToString("O");
        copy["reservedUntil"] = "";

        foreach (Reservation reservation in _state.Reservations.Where(item =>
            item.ReaderId == readerId && item.BookId == bookId && item.InventoryNumber == inventoryNumber &&
            item.Status == "ReadyForPickup"))
            reservation.Status = "Completed";

        _state.Loans.Add(loan);
        _notifications.Send(readerId, $"Выдача оформлена. Верните книгу до {loan.DueAt:dd.MM.yyyy}.");
        return loan;
    }

    public Loan Return(string inventoryNumber)
    {
        ExpireReservations();
        Dictionary<string, string> copy = _catalog.FindCopy(inventoryNumber)
            ?? throw new InvalidOperationException("Экземпляр не найден.");
        Loan loan = _state.Loans.FirstOrDefault(item => item.InventoryNumber == inventoryNumber && item.ReturnedAt == null)
            ?? throw new InvalidOperationException("Активная выдача для этого экземпляра не найдена.");

        loan.ReturnedAt = DateTime.Now;
        copy["status"] = "Available";
        copy["currentReaderId"] = "";
        copy["dueDate"] = "";
        copy["reservedUntil"] = "";

        AssignWaitingReservations(loan.BookId);
        return loan;
    }

    public void CancelReservation(string reservationId)
    {
        Reservation reservation = _state.Reservations.FirstOrDefault(item => item.ReservationId == reservationId)
            ?? throw new InvalidOperationException("Бронирование не найдено.");
        if (reservation.Status is not ("Waiting" or "ReadyForPickup"))
            throw new InvalidOperationException("Это бронирование уже завершено или отменено.");

        if (reservation.Status == "ReadyForPickup" && !string.IsNullOrEmpty(reservation.InventoryNumber))
        {
            Dictionary<string, string>? copy = _catalog.FindCopy(reservation.InventoryNumber);
            if (copy != null && copy.GetValueOrDefault("currentReaderId") == reservation.ReaderId)
            {
                copy["status"] = "Available";
                copy["currentReaderId"] = "";
                copy["reservedUntil"] = "";
            }
        }
        reservation.Status = "Cancelled";
        AssignWaitingReservations(reservation.BookId);
    }

    public void AssignWaitingReservations(string bookId)
    {
        List<Reservation> waiting = _state.Reservations
            .Where(item => item.BookId == bookId && item.Status == "Waiting")
            .OrderBy(item => item.CreatedAt).ToList();
        if (waiting.Count == 0) return;

        foreach (var available in _catalog.CopiesForBook(bookId)
            .Where(item => item.Value.GetValueOrDefault("status") == "Available").ToList())
        {
            Reservation? next = waiting.FirstOrDefault();
            if (next == null) break;

            DateTime readyUntil = DateTime.Now.AddDays(3);
            next.Status = "ReadyForPickup";
            next.InventoryNumber = available.Key;
            next.ReadyUntil = readyUntil;
            available.Value["status"] = "Reserved";
            available.Value["currentReaderId"] = next.ReaderId;
            available.Value["reservedUntil"] = readyUntil.ToString("O");
            Book? book = _catalog.FindBook(bookId);
            _notifications.Send(next.ReaderId, $"Книга «{book?.Title}» готова к получению до {readyUntil:dd.MM.yyyy}.");
            waiting.Remove(next);
        }
    }

    public void ExpireReservations()
    {
        var affectedBookIds = new HashSet<string>();
        foreach (Reservation reservation in _state.Reservations.Where(item =>
            item.Status == "ReadyForPickup" && item.ReadyUntil.HasValue && item.ReadyUntil.Value < DateTime.Now).ToList())
        {
            string releasedInventoryNumber = reservation.InventoryNumber;
            Dictionary<string, string>? releasedCopy = string.IsNullOrEmpty(releasedInventoryNumber)
                ? null
                : _catalog.FindCopy(releasedInventoryNumber);
            if (releasedCopy != null && releasedCopy.GetValueOrDefault("currentReaderId") == reservation.ReaderId)
            {
                releasedCopy["status"] = "Available";
                releasedCopy["currentReaderId"] = "";
                releasedCopy["reservedUntil"] = "";
            }

            reservation.Status = "Expired";
            reservation.InventoryNumber = "";
            reservation.ReadyUntil = null;
            affectedBookIds.Add(reservation.BookId);
        }

        foreach (string bookId in affectedBookIds)
            AssignWaitingReservations(bookId);
    }
}

internal sealed class LibraryManager
{
    private readonly LibraryState _state;
    private readonly JsonLibraryRepository _repository;
    private readonly BookCatalog _catalog;
    private readonly ReaderRegistry _readers;
    private readonly CirculationManager _circulation;

    public LibraryManager(JsonLibraryRepository repository, LibraryState state)
    {
        _repository = repository;
        _state = state;
        _catalog = new BookCatalog(state);
        _readers = new ReaderRegistry(state);
        _circulation = new CirculationManager(state, _catalog, _readers, new ConsoleNotificationAdapter());
        _circulation.ExpireReservations();
        Save();
    }

    public IEnumerable<Book> SearchBooks(string title, string author) => _catalog.SearchBooks(title, author);
    public IEnumerable<KeyValuePair<string, Dictionary<string, string>>> CopiesForBook(string bookId) => _catalog.CopiesForBook(bookId);
    public Book? FindBook(string id) => _catalog.FindBook(id);
    public Mychennik? FindReader(string id) => _readers.Find(id);
    public IEnumerable<Loan> Loans => _state.Loans;
    public IEnumerable<Reservation> Reservations => _state.Reservations;

    public void AddBook(Book book) { _catalog.AddBook(book); Save(); }
    public void AddCopy(string bookId, string inventory, string location)
    {
        _catalog.AddCopy(bookId, inventory, location);
        _circulation.AssignWaitingReservations(bookId);
        Save();
    }
    public void WriteOffCopy(string inventory) { _catalog.WriteOffCopy(inventory); Save(); }
    public Mychennik RegisterReader(string name, string phone, string email)
    { Mychennik reader = _readers.Register(name, phone, email); Save(); return reader; }
    public Reservation ReserveBook(string readerId, string bookId)
    { Reservation reservation = _circulation.Reserve(readerId, bookId); Save(); return reservation; }
    public Loan IssueBook(string readerId, string inventory, int days)
    { Loan loan = _circulation.Issue(readerId, inventory, days); Save(); return loan; }
    public Loan ReturnBook(string inventory) { Loan loan = _circulation.Return(inventory); Save(); return loan; }
    public void CancelReservation(string id) { _circulation.CancelReservation(id); Save(); }
    private void Save() => _repository.Save(_state);
}

internal static class Program
{
    private static LibraryManager _library = null!;

    private static void Main()
    {
        try
        {
            string dataDirectory = FindDataDirectory();
            var repository = new JsonLibraryRepository(dataDirectory);
            LibraryState state = repository.Load();
            _library = new LibraryManager(repository, state);
            Console.WriteLine("=== Информационная система библиотеки — монолит ===");
            Console.WriteLine($"Загружено книг: {state.Books.Count}; читателей: {state.Readers.Count}.");
            Console.WriteLine($"Демонстрационные ID читателей: {string.Join(", ", state.Readers.Select(item => item.Id))}");
            RunMenu();
        }
        catch (Exception exception)
        {
            Console.WriteLine("Не удалось запустить программу: " + exception.Message);
            Console.WriteLine("Проверьте, что папка Data с InitialLibraryData.json находится рядом с проектом.");
            Console.ReadKey();
        }
    }

    private static string FindDataDirectory()
    {
        foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            DirectoryInfo? current = new DirectoryInfo(start);
            while (current != null)
            {
                string candidate = Path.Combine(current.FullName, "Data");
                if (File.Exists(Path.Combine(candidate, "InitialLibraryData.json"))) return candidate;
                current = current.Parent;
            }
        }
        return Path.Combine(Environment.CurrentDirectory, "Data");
    }

    private static void RunMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("1. Поиск книг");
            Console.WriteLine("2. Регистрация читателя");
            Console.WriteLine("3. Добавление книги и экземпляров");
            Console.WriteLine("4. Добавление экземпляра к существующей книге");
            Console.WriteLine("5. Бронирование книги");
            Console.WriteLine("6. Выдача книги");
            Console.WriteLine("7. Возврат книги");
            Console.WriteLine("8. Списание экземпляра");
            Console.WriteLine("9. Активные выдачи");
            Console.WriteLine("10. История бронирований");
            Console.WriteLine("11. Отмена бронирования");
            Console.WriteLine("0. Выход");
            string choice = Read("Выберите действие: ");
            try
            {
                switch (choice)
                {
                    case "1": SearchBooks(); break;
                    case "2": RegisterReader(); break;
                    case "3": AddBook(); break;
                    case "4": AddCopy(); break;
                    case "5": ReserveBook(); break;
                    case "6": IssueBook(); break;
                    case "7": ReturnBook(); break;
                    case "8": WriteOffCopy(); break;
                    case "9": ShowActiveLoans(); break;
                    case "10": ShowReservations(); break;
                    case "11": CancelReservation(); break;
                    case "0": return;
                    default: Console.WriteLine("Неизвестный пункт меню."); break;
                }
            }
            catch (Exception exception)
            {
                Console.WriteLine("Операция не выполнена: " + exception.Message);
            }
        }
    }

    private static void SearchBooks()
    {
        string title = Read("Название (Enter — любое): ");
        string author = Read("Автор (Enter — любой): ");
        List<Book> books = _library.SearchBooks(title, author).ToList();
        if (books.Count == 0) { Console.WriteLine("Книги не найдены."); return; }
        foreach (Book book in books)
        {
            Console.WriteLine($"{book.BookId} | {book.Title} | {book.Author} | {book.Year}");
            Console.WriteLine("  " + book.Description);
            foreach (var copy in _library.CopiesForBook(book.BookId))
                Console.WriteLine($"  {copy.Key} | {copy.Value.GetValueOrDefault("status")} | {copy.Value.GetValueOrDefault("location")}");
        }
    }

    private static void RegisterReader()
    {
        Mychennik reader = _library.RegisterReader(Read("ФИО: "), Read("Телефон: "), Read("Email: "));
        Console.WriteLine($"Читатель зарегистрирован. ID: {reader.Id}");
    }

    private static void AddBook()
    {
        var book = new Book
        {
            BookId = Read("ID книги: "),
            Title = Read("Название: "),
            Author = Read("Автор: "),
            Year = ReadInt("Год издания: ", 1, DateTime.Now.Year),
            Description = Read("Описание: ")
        };
        _library.AddBook(book);
        Console.WriteLine("Библиографическая запись добавлена.");
        int count = ReadInt("Количество экземпляров для добавления: ", 0, 100);
        for (int i = 0; i < count; i++)
        {
            Console.WriteLine($"Экземпляр {i + 1} из {count}.");
            _library.AddCopy(book.BookId, Read("Инвентарный номер: "), Read("Место хранения: "));
            Console.WriteLine("Экземпляр добавлен.");
        }
    }

    private static void AddCopy()
    {
        _library.AddCopy(Read("ID книги: "), Read("Инвентарный номер: "), Read("Место хранения: "));
        Console.WriteLine("Экземпляр добавлен.");
    }

    private static void ReserveBook()
    {
        Reservation reservation = _library.ReserveBook(Read("ID читателя: "), Read("ID книги: "));
        Console.WriteLine($"Бронь {reservation.ReservationId}; статус: {reservation.Status}; до: {reservation.ReadyUntil?.ToString("dd.MM.yyyy") ?? "ожидание возврата"}.");
    }

    private static void IssueBook()
    {
        Loan loan = _library.IssueBook(Read("ID читателя: "), Read("Инвентарный номер: "), ReadInt("Срок в днях (1–60): ", 1, 60));
        Console.WriteLine($"Выдача {loan.LoanId} оформлена. Вернуть до {loan.DueAt:dd.MM.yyyy}.");
    }

    private static void ReturnBook()
    {
        Loan loan = _library.ReturnBook(Read("Инвентарный номер: "));
        Console.WriteLine($"Экземпляр {loan.InventoryNumber} возвращён.");
    }

    private static void WriteOffCopy()
    {
        _library.WriteOffCopy(Read("Инвентарный номер: "));
        Console.WriteLine("Экземпляр списан.");
    }

    private static void ShowActiveLoans()
    {
        List<Loan> items = _library.Loans.Where(item => item.ReturnedAt == null).ToList();
        if (items.Count == 0) { Console.WriteLine("Активных выдач нет."); return; }
        foreach (Loan loan in items)
            Console.WriteLine($"{loan.LoanId} | {loan.InventoryNumber} | читатель {loan.ReaderId} | вернуть до {loan.DueAt:dd.MM.yyyy}");
    }

    private static void ShowReservations()
    {
        List<Reservation> items = _library.Reservations.OrderByDescending(item => item.CreatedAt).ToList();
        if (items.Count == 0) { Console.WriteLine("История бронирований пуста."); return; }
        foreach (Reservation reservation in items)
            Console.WriteLine($"{reservation.ReservationId} | книга {reservation.BookId} | читатель {reservation.ReaderId} | {reservation.Status} | {reservation.CreatedAt:dd.MM.yyyy}");
    }

    private static void CancelReservation()
    {
        _library.CancelReservation(Read("ID бронирования: "));
        Console.WriteLine("Бронирование отменено.");
    }

    private static string Read(string prompt)
    {
        Console.Write(prompt);
        return (Console.ReadLine() ?? "").Trim();
    }

    private static int ReadInt(string prompt, int minimum, int maximum)
    {
        while (true)
        {
            string value = Read(prompt);
            if (int.TryParse(value, out int result) && result >= minimum && result <= maximum) return result;
            Console.WriteLine($"Введите целое число от {minimum} до {maximum}.");
        }
    }
}

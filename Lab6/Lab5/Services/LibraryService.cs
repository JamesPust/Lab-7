using System.Text;
using Blazor_Lab_Starter_Code;

namespace Lab5.Services;

internal class LibraryService
{
    private readonly object _lock = new();
    private readonly string _booksPath;
    private readonly string _usersPath;

    private readonly List<Book> _books = new();
    private readonly List<User> _users = new();
    private readonly Dictionary<User, List<Book>> _borrowedBooks = new();

    public LibraryService(IWebHostEnvironment env)
    {
        _booksPath = Path.Combine(env.ContentRootPath, "Data", "Books.csv");
        _usersPath = Path.Combine(env.ContentRootPath, "Data", "Users.csv");
        ReadBooks();
        ReadUsers();
    }

    //Reading

    public void ReadBooks()
    {
        lock (_lock)
        {
            _books.Clear();
            foreach (var f in ReadRecords(_booksPath, 4))
                _books.Add(new Book { Id = int.Parse(f[0]), Title = f[1], Author = f[2], ISBN = f[3] });
        }
    }

    public void ReadUsers()
    {
        lock (_lock)
        {
            _users.Clear();
            foreach (var f in ReadRecords(_usersPath, 3))
                _users.Add(new User { Id = int.Parse(f[0]), Name = f[1], Email = f[2] });
        }
    }

    //Books

    public List<Book> GetBooks() { lock (_lock) return _books.ToList(); }

    public Book? GetBook(int id) { lock (_lock) return _books.FirstOrDefault(b => b.Id == id); }

    public void AddBook(Book book)
    {
        lock (_lock)
        {
            book.Id = _books.Count > 0 ? _books.Max(b => b.Id) + 1 : 1;
            _books.Add(book);
            WriteBooks();
        }
    }

    public void EditBook(int id, Book updated)
    {
        lock (_lock)
        {
            var book = _books.FirstOrDefault(b => b.Id == id);
            if (book is null) return;
            book.Title = updated.Title;
            book.Author = updated.Author;
            book.ISBN = updated.ISBN;
            WriteBooks();
        }
    }

    public void DeleteBook(int id)
    {
        lock (_lock)
        {
            if (_books.RemoveAll(b => b.Id == id) == 0) return;
            foreach (var user in _borrowedBooks.Keys.ToList())
            {
                _borrowedBooks[user].RemoveAll(b => b.Id == id);
                if (_borrowedBooks[user].Count == 0) _borrowedBooks.Remove(user);
            }
            WriteBooks();
        }
    }

    //Users

    public List<User> GetUsers() { lock (_lock) return _users.ToList(); }

    public User? GetUser(int id) { lock (_lock) return _users.FirstOrDefault(u => u.Id == id); }

    public void AddUser(User user)
    {
        lock (_lock)
        {
            user.Id = _users.Count > 0 ? _users.Max(u => u.Id) + 1 : 1;
            _users.Add(user);
            WriteUsers();
        }
    }

    public void EditUser(int id, User updated)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user is null) return;
            user.Name = updated.Name;
            user.Email = updated.Email;
            WriteUsers();
        }
    }

    public void DeleteUser(int id)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == id);
            if (user is null) return;
            _users.Remove(user);
            _borrowedBooks.Remove(user);
            WriteUsers();
        }
    }

    //Borrowing

    public List<Book> GetAvailableBooks()
    {
        lock (_lock)
        {
            var borrowed = _borrowedBooks.Values.SelectMany(l => l).Select(b => b.Id).ToHashSet();
            return _books.Where(b => !borrowed.Contains(b.Id)).ToList();
        }
    }

    public Dictionary<User, List<Book>> GetBorrowedBooks()
    {
        lock (_lock) return _borrowedBooks.ToDictionary(e => e.Key, e => e.Value.ToList());
    }

    public void BorrowBook(int userId, int bookId)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            var book = _books.FirstOrDefault(b => b.Id == bookId);
            if (user is null || book is null || _borrowedBooks.Values.Any(l => l.Contains(book))) return;

            if (!_borrowedBooks.TryGetValue(user, out var list))
                _borrowedBooks[user] = list = new List<Book>();
            list.Add(book);
        }
    }

    public void ReturnBook(int userId, int bookId)
    {
        lock (_lock)
        {
            var user = _users.FirstOrDefault(u => u.Id == userId);
            if (user is null || !_borrowedBooks.TryGetValue(user, out var list)) return;

            list.RemoveAll(b => b.Id == bookId);
            if (list.Count == 0) _borrowedBooks.Remove(user);
        }
    }

    //CSV helpers

    private void WriteBooks() =>
        File.WriteAllLines(_booksPath, _books.Select(b => ToCsv(b.Id.ToString(), b.Title, b.Author, b.ISBN)));

    private void WriteUsers() =>
        File.WriteAllLines(_usersPath, _users.Select(u => ToCsv(u.Id.ToString(), u.Name, u.Email)));

    private static IEnumerable<string[]> ReadRecords(string path, int minFields)
    {
        if (!File.Exists(path)) yield break;

        foreach (var line in File.ReadLines(path))
        {
            var fields = ParseCsvLine(line);
            if (fields.Length >= minFields && int.TryParse(fields[0], out _))
                yield return fields;
        }
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else current.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { fields.Add(current.ToString().Trim()); current.Clear(); }
            else current.Append(c);
        }

        fields.Add(current.ToString().Trim());
        return fields.ToArray();
    }

    private static string ToCsv(params string[] fields) =>
        string.Join(",", fields.Select(f =>
            f.IndexOfAny(new[] { ',', '"' }) >= 0 ? "\"" + f.Replace("\"", "\"\"") + "\"" : f));
}

using Blazor_Lab_Starter_Code;
using Lab5.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace Lab5.Tests;

public class Lab6Tests
{
    //Test 1 ReadBooks loads every record in file books

    [Fact]
    public void Test01_ReadBooks_LoadsEveryRecordBooks()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.ReadBooks();
        var books = lib.Service.GetBooks();

        Assert.Equal(3, books.Count);
        Assert.Equal(1, books[0].Id);
        Assert.Equal("Dune", books[0].Title);
        Assert.Equal("Frank Herbert", books[0].Author);
        Assert.Equal("111", books[0].ISBN);
    }

    //Test 2 ReadBooks Keeps comma in title

    [Fact]
    public void Test02_ReadBooks_KeepsCommaInTitle()
    {
        using var lib = new TestLibrary(books: TestLibrary.Lines("2,\"Slumber Party Massacre, The\",Alecia Polycote,057219088-3"));
        lib.Service.ReadBooks();
        var book = Assert.Single(lib.Service.GetBooks());

        Assert.Equal("Slumber Party Massacre, The", book.Title);
        Assert.Equal("Alecia Polycote", book.Author);
        Assert.Equal("057219088-3", book.ISBN);
    }

    //Test 3 ReadBook skips bad line

    [Theory]
    [InlineData("")]
    [InlineData("5,Only Three,Fields")]
    [InlineData("x,Bad Id,Author,ISBN")]
    [InlineData("Id,Title,Author,ISBN")]
    public void Test03_ReadBooks_SkipsBadLine(string badline)
    {
        using var lib = new TestLibrary(books: TestLibrary.Lines("1,Dune,Frank Herbert,111", badline));
        lib.Service.ReadBooks();
        var book = Assert.Single(lib.Service.GetBooks());

        Assert.Equal("Dune", book.Title);
    }

    //Test 4 ReadBooks with missing file returns empty list

    [Fact]
    public void Test04_ReadBooks_MissingFileEmptyList()
    {
        using var lib = new TestLibrary(books: null);
        lib.Service.ReadBooks();

        Assert.Empty(lib.Service.GetBooks());
    }

    //Test 5 ReadUsers loads every record in the file users

    [Fact]
    public void Test05_ReadUsers_LoadsEveryRecordUsers()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.ReadUsers();
        var books = lib.Service.GetUsers();

        Assert.Equal(2, users.Count);
        Assert.Equal("Ann", users[0].Name);
        Assert.Equal("ann@example.com", users[0].Email);
    }

    //Test 6 Add book saves to books.csv

    [Fact]
    public void Test06_AddBook_SavesToBooks()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.AddBook(new Book { Title = "Hamlet", Author = "Shakespeare", ISBN = "444"});
        var reloaded = lib.NewService().GetBooks();

        Assert.Equal(4, reloaded.Count);
        Assert.Contains(reloaded, b => b.Id == 4 && b.Title == "Hamlet");
    }






    //Test 7 EditBook changes feilds and saves to Books.csv

    [Fact]
    public void Test07_EditBook_ChangesTheFieldsAndSaves()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.EditBook(2, new Book { Title = "Emma (2nd ed.)", Author = "J. Austen", ISBN = "999" });
        var reloaded = lib.NewService().GetBook(2)!;

        Assert.Equal("Emma (2nd ed.)", lib.Service.GetBook(2)!.Title);
        Assert.Equal("Emma (2nd ed.)", reloaded.Title);
        Assert.Equal("J. Austen", reloaded.Author);
        Assert.Equal("999", reloaded.ISBN);
        Assert.Equal("Dune", lib.Service.GetBook(1)!.Title);
    }

    //Test 8 EditBook with unknown id doesnt change anything

    [Fact]
    public void Test08_EditBook_UnknownIdChangesNothing()
    {
        using var lib = new TestLibrary(books: TestLibrary.UnnormalizedBooks);
        var fileBefore = lib.BooksFile;
        lib.Service.EditBook(42, new Book { Title = "X", Author = "X", ISBN = "X" });

        Assert.DoesNotContain(lib.Service.GetBooks(), b => b.Title == "X");
        Assert.Equal(fileBefore, lib.BooksFile);
    }

    //Test 9 DeleteBook deletes and saves

    [Fact]
    public void Test09_DeleteBook_RemovesAndSaves()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.DeleteBook(2);
        var reloaded = lib.NewService().GetBooks();

        Assert.Null(lib.Service.GetBook(2));
        Assert.Equal(new[] { 1, 3 }, reloaded.Select(b => b.Id));
    }

    //Test 10 DeleteBook with unknown id changes nothing

    [Fact]
    public void Test10_DeleteBook_UnknownIdChangesNothing()
    {
        using var lib = new TestLibrary(books: TestLibrary.UnnormalizedBooks);
        var fileBefore = lib.BooksFile;
        lib.Service.DeleteBook(42);

        Assert.Equal(3, lib.Service.GetBooks().Count);
        Assert.Equal(fileBefore, lib.BooksFile);
    }

    //Test 11 EditUser changes name and email and saves

    [Fact]
    public void Test11_EditUser_ChangesNameAndEmail()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.EditUser(2, new User { Name = "Robert", Email = "robert@example.com" });
        var reloaded = lib.NewService().GetUser(2)!;

        Assert.Equal("Robert", reloaded.Name);
        Assert.Equal("robert@example.com", reloaded.Email);
        Assert.Equal("Ann", lib.Service.GetUser(1)!.Name); 
    }

    //Test 12 DeleteUser Deletes user and saves

    [Fact]
    public void Test12_DeleteUser_RemovesTheUser()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.DeleteUser(1);
        var reloaded = lib.NewService().GetUsers();

        Assert.Null(lib.Service.GetUser(1));
        var user = Assert.Single(reloaded);
        Assert.Equal("Bob", user.Name);
    }

    //Test 13 BorrowBook Moves book from available to the user

    [Fact]
    public void Test13_BorrowBook_BookLeavesAvailable()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId: 1, bookId: 2);
        var entry = Assert.Single(lib.Service.GetBorrowedBooks());

        Assert.Equal("Ann", entry.Key.Name);
        Assert.Equal(new[] { 2 }, entry.Value.Select(b => b.Id));
        Assert.Equal(new[] { 1, 3 }, lib.Service.GetAvailableBooks().Select(b => b.Id));
        Assert.Equal(3, lib.Service.GetBooks().Count);
    }

    //Test 14 BorrowBook with unknown user or book does nothing

    [Theory]
    [InlineData(99, 1)]
    [InlineData(1, 99)]
    public void Test14_BorrowBook_UnknownUserOrBookIsIgnored(int userId, int bookId)
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId, bookId);

        Assert.Empty(lib.Service.GetBorrowedBooks());
        Assert.Equal(3, lib.Service.GetAvailableBooks().Count);
    }

    //Test 15 BorrowBook that someone already has does nothing

    [Fact]
    public void Test15_BorrowBook_AlreadyBorrowedIsIgnored()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId: 1, bookId: 1);
        lib.Service.BorrowBook(userId: 2, bookId: 1);
        var entry = Assert.Single(lib.Service.GetBorrowedBooks());

        Assert.Equal("Ann", entry.Key.Name);
    }

    //Test 16 ReturnBook makes the book available again

    [Fact]
    public void Test16_ReturnBook_BookBecomesAvailable()
    { 
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId: 1, bookId: 2);
        lib.Service.ReturnBook(userId: 1, bookId: 2);

        Assert.Empty(lib.Service.GetBorrowedBooks());
        Assert.Equal(3, lib.Service.GetAvailableBooks().Count);
    }

    //Test 17 DeleteBook on a borrowed book deletes it


    [Fact]
    public void Test17_DeleteBook_BookBorrowedRemovesFromBorrowed()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId: 1, bookId: 1);
        lib.Service.DeleteBook(1);

        Assert.Empty(lib.Service.GetBorrowedBooks());
    }
    //Test 18 DeleteUser returns books they borrowed

    [Fact]
    public void Test18_DeleteUser_UserBorrowedBooksAvailableAgain()
    {
        using var lib = TestLibrary.WithSampleData();
        lib.Service.BorrowBook(userId: 1, bookId: 1);
        lib.Service.BorrowBook(userId: 1, bookId: 2);
        lib.Service.DeleteUser(1);

        Assert.Empty(lib.Service.GetBorrowedBooks());
        Assert.Equal(3, lib.Service.GetAvailableBooks().Count);
    }

}

//Test Helpers

/// <summary>
/// Gives each test its own throw-away Data folder
/// Disposing it deletes the folder.
/// </summary>
internal sealed class TestLibrary : IDisposable
{
    public static string Lines(params string[] lines) => string.Join("\r\n", lines) + "\r\n";

    public static readonly string SampleBooks = Lines(
        "1,Dune,Frank Herbert,111",
        "2,Emma,Jane Austen,222",
        "3,Ulysses,James Joyce,333");

    public static readonly string SampleUsers = Lines(
        "1,Ann,ann@example.com",
        "2,Bob,bob@example.com");

    // "Dune " has a trailing space; if the service rewrites the file the space disappears,
    // which lets a test prove that the file was not rewritten.
    public static readonly string UnnormalizedBooks = Lines(
        "1,Dune ,Frank Herbert,111",
        "2,Emma,Jane Austen,222",
        "3,Ulysses,James Joyce,333");

    private readonly string _root;

    public string BooksPath => Path.Combine(_root, "Data", "Books.csv");
    public string UsersPath => Path.Combine(_root, "Data", "Users.csv");
    public string BooksFile => File.ReadAllText(BooksPath);

    /// <summary>The service under test already loaded from the CSV text the test supplied.</summary>
    public LibraryService Service { get; }

    /// <param name="users">Text for Users.csv, or null to leave the file missing.</param>
    public TestLibrary(string? books = null, string? users = null)
    {
        _root = Path.Combine(Path.GetTempPath(), "Lab5Tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(_root, "Data"));
        if (books is not null) File.WriteAllText(BooksPath, books);
        if (users is not null) File.WriteAllText(UsersPath, users);
        Service = NewService();
    }

    public static TestLibrary WithSampleData() => new(SampleBooks, SampleUsers);

    /// <summary>A brand-new service reading the same folder, like a server restart.</summary>
    public LibraryService NewService() => new(new FakeWebHostEnvironment(_root));

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); }
        catch (IOException) { }
    }
}

internal sealed class FakeWebHostEnvironment : IWebHostEnvironment
{
    public FakeWebHostEnvironment(string contentRootPath) => ContentRootPath = contentRootPath;
    public string ContentRootPath { get; set; }
    public string ApplicationName { get; set; } = "Lab5.Tests";
    public string EnvironmentName { get; set; } = "Development";
    public string WebRootPath { get; set; } = "";
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
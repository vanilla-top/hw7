using Microsoft.Data.Sqlite;

namespace LibraryApp;

internal class Program
{
    private const string ConnectionString = "Data Source=library.db";

    private static void Main()
    {
        try
        {
            InitializeDatabase();
            RunMenu();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Критическая ошибка: {ex.Message}");
        }
    }

    private static void InitializeDatabase()
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            CREATE TABLE IF NOT EXISTS Books (
                Id     INTEGER PRIMARY KEY AUTOINCREMENT,
                Title  TEXT    NOT NULL,
                Author TEXT,
                Year   INTEGER,
                Price  REAL
            );";
        command.ExecuteNonQuery();
        Console.WriteLine("База данных готова.\n");
    }

    private static void AddBook(string title, string author, int year, double price)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            INSERT INTO Books (Title, Author, Year, Price)
            VALUES (@title, @author, @year, @price);";
        command.Parameters.AddWithValue("@title",  title);
        command.Parameters.AddWithValue("@author", author);
        command.Parameters.AddWithValue("@year",   year);
        command.Parameters.AddWithValue("@price",  price);

        int rows = command.ExecuteNonQuery();
        Console.WriteLine($"Добавлено строк: {rows}");
    }

    private static void ShowAllBooks()
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Title, Author, Year, Price FROM Books ORDER BY Id;";

        using var reader = command.ExecuteReader();

        Console.WriteLine(new string('-', 70));
        Console.WriteLine($"{"Id",-4}{"Title",-25}{"Author",-20}{"Year",-6}{"Price",8}");
        Console.WriteLine(new string('-', 70));

        if (!reader.HasRows)
        {
            Console.WriteLine("(таблица пуста)");
        }
        else
        {
            while (reader.Read())
            {
                long   id     = reader.GetInt64(0);
                string title  = reader.GetString(1);
                string author = reader.IsDBNull(2) ? "-" : reader.GetString(2);
                int    year   = reader.IsDBNull(3) ? 0   : reader.GetInt32(3);
                double price  = reader.IsDBNull(4) ? 0   : reader.GetDouble(4);

                Console.WriteLine($"{id,-4}{Truncate(title, 24),-25}{Truncate(author, 19),-20}{year,-6}{price,8:F2}");
            }
        }
        Console.WriteLine(new string('-', 70));
        Console.WriteLine();
    }

    private static void FindByAuthor(string author)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Id, Title, Author, Year, Price
            FROM Books
            WHERE Author LIKE @pattern
            ORDER BY Year;";
        command.Parameters.AddWithValue("@pattern", $"%{author}%");

        using var reader = command.ExecuteReader();

        Console.WriteLine($"\nРезультаты поиска по автору «{author}»:");
        bool found = false;
        while (reader.Read())
        {
            found = true;
            Console.WriteLine(
                $"  #{reader.GetInt64(0)}: «{reader.GetString(1)}» — {reader.GetString(2)}, " +
                $"{reader.GetInt32(3)}, {reader.GetDouble(4):F2} руб.");
        }
        if (!found) Console.WriteLine("  Ничего не найдено.");
        Console.WriteLine();
    }

    private static void UpdatePrice(int id, double newPrice)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE Books SET Price = @price WHERE Id = @id;";
        command.Parameters.AddWithValue("@price", newPrice);
        command.Parameters.AddWithValue("@id",    id);

        int rows = command.ExecuteNonQuery();
        Console.WriteLine(rows > 0
            ? $"Цена книги с Id={id} изменена на {newPrice:F2}."
            : $"Книга с Id={id} не найдена.");
    }

    private static void DeleteBook(int id)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Books WHERE Id = @id;";
        command.Parameters.AddWithValue("@id", id);

        int rows = command.ExecuteNonQuery();
        Console.WriteLine(rows > 0
            ? $"Книга с Id={id} удалена."
            : $"Книга с Id={id} не найдена.");
    }

    private static void ShowBooksByPriceRange(double min, double max)
    {
        using var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
            SELECT Title, Author, Year, Price
            FROM Books
            WHERE Price BETWEEN @min AND @max
            ORDER BY Price DESC;";
        command.Parameters.AddWithValue("@min", min);
        command.Parameters.AddWithValue("@max", max);

        using var reader = command.ExecuteReader();
        Console.WriteLine($"\nКниги с ценой от {min:F2} до {max:F2}:");
        bool any = false;
        while (reader.Read())
        {
            any = true;
            Console.WriteLine(
                $"  «{reader.GetString(0)}» — {reader.GetString(1)}, " +
                $"{reader.GetInt32(2)}, {reader.GetDouble(3):F2} руб.");
        }
        if (!any) Console.WriteLine("  Нет книг в этом диапазоне.");
        Console.WriteLine();
    }

    private static void RunMenu()
    {
        bool exit = false;
        while (!exit)
        {
            Console.WriteLine("=== Библиотека книг ===");
            Console.WriteLine("1. Добавить книгу");
            Console.WriteLine("2. Показать все книги");
            Console.WriteLine("3. Найти по автору");
            Console.WriteLine("4. Изменить цену");
            Console.WriteLine("5. Удалить книгу");
            Console.WriteLine("6. Отчёт по диапазону цен (бонус)");
            Console.WriteLine("0. Выход");
            Console.Write("Выбор: ");

            string? choice = Console.ReadLine();
            try
            {
                switch (choice)
                {
                    case "1": AddBookInteractive();         break;
                    case "2": ShowAllBooks();               break;
                    case "3": FindByAuthorInteractive();    break;
                    case "4": UpdatePriceInteractive();     break;
                    case "5": DeleteInteractive();          break;
                    case "6": PriceRangeInteractive();      break;
                    case "0": exit = true;                  break;
                    default:  Console.WriteLine("Нет такого пункта.\n"); break;
                }
            }
            catch (SqliteException ex)
            {
                Console.WriteLine($"Ошибка БД: {ex.Message}\n");
            }
            catch (FormatException)
            {
                Console.WriteLine("Неверный формат ввода.\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}\n");
            }
        }
        Console.WriteLine("До свидания!");
    }

    private static void AddBookInteractive()
    {
        Console.Write("Название: ");  string title  = Console.ReadLine() ?? "";
        Console.Write("Автор: ");     string author = Console.ReadLine() ?? "";
        Console.Write("Год: ");       int    year   = int.Parse(Console.ReadLine() ?? "0");
        Console.Write("Цена: ");      double price  = double.Parse(Console.ReadLine() ?? "0");
        AddBook(title, author, year, price);
        Console.WriteLine();
    }

    private static void FindByAuthorInteractive()
    {
        Console.Write("Автор: ");
        FindByAuthor(Console.ReadLine() ?? "");
    }

    private static void UpdatePriceInteractive()
    {
        Console.Write("Id книги: ");  int id = int.Parse(Console.ReadLine() ?? "0");
        Console.Write("Новая цена: "); double p = double.Parse(Console.ReadLine() ?? "0");
        UpdatePrice(id, p);
        Console.WriteLine();
    }

    private static void DeleteInteractive()
    {
        Console.Write("Id книги: ");
        DeleteBook(int.Parse(Console.ReadLine() ?? "0"));
        Console.WriteLine();
    }

    private static void PriceRangeInteractive()
    {
        Console.Write("Мин. цена: "); double min = double.Parse(Console.ReadLine() ?? "0");
        Console.Write("Макс. цена: "); double max = double.Parse(Console.ReadLine() ?? "0");
        ShowBooksByPriceRange(min, max);
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..(max - 1)] + "…";
}
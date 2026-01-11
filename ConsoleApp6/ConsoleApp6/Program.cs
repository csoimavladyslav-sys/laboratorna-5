using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

class Product
{
    public int Id;
    public string Name;
    public double Price;

    public Product(int id, string name, double price)
    {
        Id = id;
        Name = name;
        Price = price;
    }

    public override string ToString() => $"{Id},{Name},{Price}";
}

class Program
{
    // Шляхи до файлів
    const string MenuFile = "menu.csv";
    const string UsersFile = "users.csv";
    const string MenuHeader = "Id,Name,Price";
    const string UsersHeader = "Id,Email,PasswordHash";

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        // Ініціалізація файлів та перевірка шапок
        EnsureFileExists(MenuFile, MenuHeader);
        EnsureFileExists(UsersFile, UsersHeader);

        // Спроба входу
        if (!LoginSystem())
        {
            Console.WriteLine("Доступ заборонено. Програма завершується.");
            return;
        }

        // Початкове наповнення, якщо файл меню порожній
        if (GetProducts().Count == 0) InitMenu();

        int choice;
        do
        {
            Console.Clear();
            Console.WriteLine("=== Кафе-бар Vafelka (File System) ===\n");
            Console.WriteLine("1. Меню та оформлення замовлення");
            Console.WriteLine("2. Вивести меню (таблиця)");
            Console.WriteLine("3. Додати елемент");
            Console.WriteLine("4. Пошук");
            Console.WriteLine("5. Видалення");
            Console.WriteLine("6. Сортування");
            Console.WriteLine("7. Статистика");
            Console.WriteLine("0. Вихід");

            Console.Write("\nВаш вибір: ");
            int.TryParse(Console.ReadLine(), out choice);

            switch (choice)
            {
                case 1: MakeOrder(); break;
                case 2: ShowTable(); break;
                case 3: AddProduct(); break;
                case 4: Search(); break;
                case 5: Delete(); break;
                case 6: SortMenu(); break;
                case 7: Statistics(); break;
            }

            if (choice != 0) Pause();
        }
        while (choice != 0);
    }

    // ===== РОБОТА З ФАЙЛАМИ ТА ID =====

    static void EnsureFileExists(string path, string header)
    {
        if (!File.Exists(path) || new FileInfo(path).Length == 0)
            File.WriteAllText(path, header + Environment.NewLine);
    }

    static List<Product> GetProducts()
    {
        var list = new List<Product>();
        try
        {
            var lines = File.ReadAllLines(MenuFile).Skip(1);
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split(',');
                if (p.Length == 3 && int.TryParse(p[0], out int id) && double.TryParse(p[2], out double price))
                    list.Add(new Product(id, p[1], price));
            }
        }
        catch { /* Ігноруємо пошкоджені дані */ }
        return list;
    }

    static int GenerateId(string path)
    {
        int max = 0;
        if (!File.Exists(path)) return 1;

        var lines = File.ReadAllLines(path).Skip(1);
        foreach (var line in lines)
        {
            var parts = line.Split(',');
            if (parts.Length > 0 && int.TryParse(parts[0], out int id))
                if (id > max) max = id;
        }
        return max + 1;
    }

    // ===== АВТОРИЗАЦІЯ ТА РЕЄСТРАЦІЯ (ВИПРАВЛЕНО) =====

    static bool LoginSystem()
    {
        while (true)
        {
            Console.Clear();
            Console.WriteLine("=== Вхід у систему ===");
            Console.WriteLine("1. Вхід");
            Console.WriteLine("2. Реєстрація");
            Console.WriteLine("0. Вихід з програми");
            Console.Write("Ваш вибір: ");
            
            string mode = Console.ReadLine();

            if (mode == "0") return false;

            if (mode == "2")
            {
                RegisterUser();
                continue; // Повертаємось на початок циклу, щоб залогінитись
            }

            if (mode == "1")
            {
                Console.Write("Email: ");
                // ToLower() для ігнорування регістру
                string email = Console.ReadLine()?.Trim().ToLower(); 
                Console.Write("Пароль: ");
                string pass = Console.ReadLine();

                string inputHash = GetHash(pass);
                var lines = File.ReadAllLines(UsersFile).Skip(1);
                bool isFound = false;

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var p = line.Split(',');
                    if (p.Length == 3)
                    {
                        // Trim() видаляє зайві пробіли та символи переносу рядка з файлу
                        string fileEmail = p[1].Trim().ToLower();
                        string fileHash = p[2].Trim();

                        if (fileEmail == email && fileHash == inputHash)
                        {
                            isFound = true;
                            break;
                        }
                    }
                }

                if (isFound)
                {
                    Console.WriteLine("Успішний вхід!");
                    Pause();
                    return true;
                }
                else
                {
                    Console.WriteLine("Невірний логін або пароль!");
                    Pause();
                }
            }
        }
    }

    static void RegisterUser()
    {
        Console.Clear();
        Console.WriteLine("=== Реєстрація ===");
        Console.Write("Введіть Email: ");
        string email = Console.ReadLine()?.Trim().ToLower(); // Зберігаємо в нижньому регістрі

        if (string.IsNullOrEmpty(email)) return;

        // Перевірка унікальності
        var lines = File.ReadAllLines(UsersFile);
        if (lines.Any(l => l.ToLower().Contains(email)))
        {
            Console.WriteLine("Цей Email вже зареєстрований!");
            Pause();
            return;
        }

        Console.Write("Введіть Пароль: ");
        string passRaw = Console.ReadLine();
        if (string.IsNullOrEmpty(passRaw)) return;

        string passHash = GetHash(passRaw);
        int id = GenerateId(UsersFile);
        
        File.AppendAllText(UsersFile, $"{id},{email},{passHash}" + Environment.NewLine);
        Console.WriteLine("Реєстрація успішна! Тепер увійдіть (пункт 1).");
        Pause();
    }

    static string GetHash(string input)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(bytes);
        }
    }

    // ===== МЕТОДИ CRUD =====

    static void InitMenu()
    {
        var initial = new List<Product>
        {
            new Product(1, "Бургер", 120),
            new Product(2, "Картопля фрі", 55),
            new Product(3, "Піцца", 180),
            new Product(4, "Кока-кола", 35),
            new Product(5, "Кава", 45),
            new Product(6, "Коньяк", 75)
        };
        File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(initial.Select(p => p.ToString())));
    }

    static void MakeOrder()
    {
        Console.Clear();
        var menu = GetProducts();
        if (menu.Count == 0) { Console.WriteLine("Меню порожнє."); return; }

        for (int i = 0; i < menu.Count; i++)
            Console.WriteLine($"{i}. {menu[i].Name} - {menu[i].Price} грн");

        double total = 0;
        for (int i = 0; i < menu.Count; i++)
        {
            Console.Write($"Кількість \"{menu[i].Name}\": ");
            int.TryParse(Console.ReadLine(), out int qty);
            if (qty > 0) total += qty * menu[i].Price;
        }

        if (total == 0) return;

        double discount = new Random().Next(5, 16);
        double finalSum = total * (1 - discount / 100);
        Console.WriteLine($"\nСума: {total} грн | Знижка: {discount}% | Разом: {finalSum:F2} грн");
    }

    static void ShowTable()
    {
        var menu = GetProducts();
        Console.WriteLine("\nID  Назва            Ціна");
        Console.WriteLine("----------------------------");
        foreach (var p in menu)
            Console.WriteLine($"{p.Id,-3} {p.Name,-15} {p.Price,6} грн");
    }

    static void AddProduct()
    {
        try
        {
            int id = GenerateId(MenuFile);
            Console.Write("Назва: ");
            string name = Console.ReadLine();
            Console.Write("Ціна: ");
            if (double.TryParse(Console.ReadLine(), out double price))
            {
                File.AppendAllText(MenuFile, $"{id},{name},{price}" + Environment.NewLine);
                Console.WriteLine("Товар додано у файл!");
            }
        }
        catch { Console.WriteLine("Помилка запису."); }
    }

    static void Search()
    {
        Console.Write("Пошук за назвою: ");
        string key = Console.ReadLine().ToLower();
        var results = GetProducts().Where(p => p.Name.ToLower().Contains(key));

        foreach (var p in results)
            Console.WriteLine($"{p.Id} | {p.Name} | {p.Price} грн");
    }

    static void Delete()
    {
        Console.Write("Введіть ID для видалення: ");
        if (int.TryParse(Console.ReadLine(), out int idToDelete))
        {
            var menu = GetProducts();
            int initialCount = menu.Count;
            menu.RemoveAll(p => p.Id == idToDelete);

            if (menu.Count < initialCount)
            {
                File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(menu.Select(p => p.ToString())));
                Console.WriteLine("Видалено успішно.");
            }
            else Console.WriteLine("ID не знайдено.");
        }
    }

    static void SortMenu()
    {
        var menu = GetProducts();
        Console.WriteLine("1 - За ціною (вбудоване)\n2 - Бульбашкове");
        string c = Console.ReadLine();

        if (c == "1") menu = menu.OrderBy(p => p.Price).ToList();
        else menu = BubbleSortList(menu);

        File.WriteAllLines(MenuFile, new[] { MenuHeader }.Concat(menu.Select(p => p.ToString())));
        Console.WriteLine("Файл меню відсортовано.");
    }

    static List<Product> BubbleSortList(List<Product> list)
    {
        for (int i = 0; i < list.Count - 1; i++)
            for (int j = 0; j < list.Count - i - 1; j++)
                if (list[j].Price > list[j + 1].Price)
                {
                    var temp = list[j];
                    list[j] = list[j + 1];
                    list[j + 1] = temp;
                }
        return list;
    }

    static void Statistics()
    {
        var menu = GetProducts();
        if (menu.Count == 0) return;

        double min = menu.Min(p => p.Price);
        double max = menu.Max(p => p.Price);
        double sum = menu.Sum(p => p.Price);

        Console.WriteLine($"Кількість товарів: {menu.Count}");
        Console.WriteLine($"Найдешевший: {min} грн");
        Console.WriteLine($"Найдорожчий: {max} грн");
        Console.WriteLine($"Загальна вартість: {sum} грн");
        Console.WriteLine($"Середній чек: {sum / menu.Count:F2} грн");
    }

    static void Pause()
    {
        Console.WriteLine("\nНатисніть Enter для продовження...");
        Console.ReadLine();
    }
}
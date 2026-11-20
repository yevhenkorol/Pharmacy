using System;
using System.Globalization;
using System.Text;

namespace Pharmacy
{
    internal class Program
    {
        const int Capacity = 100;

        // паралельні масиви для зберігання записів сутності "Лікарський засіб"
        static int[] ids = new int[Capacity];
        static string[] names = new string[Capacity];
        static string[] manufacturers = new string[Capacity];
        static int[] formIds = new int[Capacity];
        static int[] quantities = new int[Capacity];
        static double[] prices = new double[Capacity];
        static int[] shelfLifeDays = new int[Capacity];
        static bool[] byPrescription = new bool[Capacity];

        static int count = 0;  // кількість заповнених записів
        static int nextId = 1; // наступний код запису

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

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
                    case "4": ShowAbout(); Pause(); break;
                    case "0": running = false; break;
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
            Console.WriteLine("1 — показати всі записи");
            Console.WriteLine("2 — додати запис");
            Console.WriteLine("4 — довідка");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true); // не показувати символ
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

        static void ShowAllMedicines()
        {
            if (count == 0)
            {
                Console.WriteLine("Записів поки немає.");
                return;
            }

            Console.WriteLine($"{"№",4}  {"Назва",-20}  {"Виробник",-18}{"Форма",6}{"К-сть",7}{"Ціна",10}{"Днів",7}{"Рецепт",8}");
            PrintLine(84);

            for (int i = 0; i < count; i++)
            {
                string mark = byPrescription[i] ? "так" : "ні";
                Console.WriteLine($"{ids[i],4}  {names[i],-20}  {manufacturers[i],-18}{formIds[i],6}{quantities[i],7}{prices[i],10:F2}{shelfLifeDays[i],7}{mark,8}");
            }

            Console.WriteLine($"\nЗаписів: {count}.");
        }

        static void AddMedicine()
        {
            // перевірка на заповненість до введення даних
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            // спершу збираємо всі поля у локальні змінні
            string name = ReadText("Назва: ");
            string manufacturer = ReadText("Виробник: ");
            int formId = ReadInt("Код форми випуску (1-6): ", 1, 6);
            int quantity = ReadInt("Кількість: ", 0, 100000);
            double price = ReadDouble("Ціна, грн: ", 0.01, 100000);
            int shelfLife = ReadInt("Термін придатності, днів: ", 1, 3650);
            bool prescription = ReadBool("За рецептом (так/ні): ");

            // записуємо значення в усі масиви під одним індексом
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

            Console.WriteLine($"Додано лікарський засіб №{ids[count - 1]}.");
        }

        static void PrintLine(int width)
        {
            Console.WriteLine(new string('-', width));
        }

        // повторює запит, доки рядок порожній
        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = (Console.ReadLine() ?? "").Trim();

                if (text.Length == 0)
                {
                    Console.WriteLine("Помилка: рядок не може бути порожнім. Спробуйте ще раз.");
                    continue;
                }
                return text;
            }
        }

        // приймає "так" або "ні" без урахування регістру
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

        // повторює запит, доки число не в межах
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                // приймаємо і кому, і крапку як десятковий роздільник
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

        // повторює запит, доки число не в межах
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
    }
}

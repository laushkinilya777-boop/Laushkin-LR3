using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using PhotoEditor.Core;

namespace PhotoEditor.ConsoleApp
{
    /// <summary>Консольный фоторедактор (ЛР3). Вся работа с картинками — в классах PhotoEditor.Core.</summary>
    public static class Program
    {
        private const string StateFile = "album.json";
        private static readonly IAlbumStorage storage = new JsonAlbumStorage();
        private static PhotoAlbum album = new PhotoAlbum();

        public static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            // Восстанавливаем состояние, если оно было сохранено
            if (File.Exists(StateFile))
            {
                album = storage.Load(StateFile);
                Console.WriteLine($"Состояние восстановлено, фотографий: {album.Photos.Count}");
            }

            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("1 - открыть фото из файла      2 - список фото и выбор");
                Console.WriteLine("3 - показать выбранное фото    4 - обрезать");
                Console.WriteLine("5 - повернуть на 90°           6 - фильтр");
                Console.WriteLine("7 - добавить надпись           8 - изменить пиксель");
                Console.WriteLine("9 - коллаж из двух фото        10 - сохранить фото в файл");
                Console.WriteLine("0 - выход (с сохранением состояния)");
                Console.Write("Выберите пункт: ");
                string choice = Console.ReadLine();
                if (choice == null) choice = "0"; // ввод закончился — выходим с сохранением

                try
                {
                    switch (choice)
                    {
                        case "1": OpenPhoto(); break;
                        case "2": SelectPhoto(); break;
                        case "3": ShowPhoto(); break;
                        case "4": CropPhoto(); break;
                        case "5": album.GetSelected().RotateRight(); Console.WriteLine("Повёрнуто: " + album.GetSelected()); break;
                        case "6": ApplyFilter(); break;
                        case "7": AddText(); break;
                        case "8": ChangePixel(); break;
                        case "9": MakeCollage(); break;
                        case "10": SavePhoto(); break;
                        case "0":
                            storage.Save(album, StateFile);
                            Console.WriteLine("Состояние сохранено. До свидания!");
                            return;
                        default: Console.WriteLine("Нет такого пункта."); break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка: " + ex.Message);
                }
            }
        }

        private static int ReadInt(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (int.TryParse(Console.ReadLine(), out int value)) return value;
                Console.WriteLine("Нужно ввести целое число.");
            }
        }

        /// <summary>Читает цвет по английскому названию (Red, White, Black, Yellow...).</summary>
        private static Color ReadColor()
        {
            while (true)
            {
                Console.Write("Цвет (Red, White, Black, Yellow, Blue...): ");
                Color color = Color.FromName(Console.ReadLine().Trim());
                if (color.IsKnownColor) return color;
                Console.WriteLine("Неизвестный цвет.");
            }
        }

        private static void OpenPhoto()
        {
            Console.Write("Путь к файлу: ");
            string path = Console.ReadLine().Trim('"', ' ');
            album.Add(Picture.Load(path));
            Console.WriteLine("Открыто: " + album.GetSelected());
        }

        private static void SelectPhoto()
        {
            if (album.Photos.Count == 0) { Console.WriteLine("Фотографий нет."); return; }
            for (int i = 0; i < album.Photos.Count; i++)
                Console.WriteLine($"{i + 1}. {album.Photos[i]}" + (i == album.SelectedIndex ? "  <- выбрано" : ""));
            album.Select(ReadInt("Номер фото: ") - 1);
            Console.WriteLine("Выбрано: " + album.GetSelected());
        }

        /// <summary>Сохраняет фото во временный файл и открывает его в стандартном просмотрщике Windows.</summary>
        private static void ShowPhoto()
        {
            string path = Path.Combine(Path.GetTempPath(), "photo_preview.png");
            album.GetSelected().Save(path);
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            Console.WriteLine("Фото открыто в программе просмотра: " + album.GetSelected());
        }

        private static void CropPhoto()
        {
            Picture p = album.GetSelected();
            Console.WriteLine($"Размер фото: {p.Width}x{p.Height}");
            p.Crop(ReadInt("X: "), ReadInt("Y: "), ReadInt("Ширина: "), ReadInt("Высота: "));
            Console.WriteLine("Обрезано: " + p);
        }

        private static void ApplyFilter()
        {
            Console.WriteLine("1 - осветлить, 2 - затемнить, 3 - чёрно-белый, 4 - негатив, 5 - сепия");
            IFilter filter;
            switch (ReadInt("Фильтр: "))
            {
                case 1: filter = new BrightnessFilter(40); break;
                case 2: filter = new BrightnessFilter(-40); break;
                case 3: filter = new GrayscaleFilter(); break;
                case 4: filter = new InvertFilter(); break;
                case 5: filter = new SepiaFilter(); break;
                default: Console.WriteLine("Нет такого фильтра."); return;
            }
            album.GetSelected().ApplyFilter(filter);
            Console.WriteLine("Применён фильтр: " + filter.Name);
        }

        private static void AddText()
        {
            Console.Write("Текст: ");
            string text = Console.ReadLine();
            int x = ReadInt("X: "), y = ReadInt("Y: "), size = ReadInt("Размер шрифта: ");
            album.GetSelected().AddText(text, x, y, ReadColor(), size);
            Console.WriteLine("Надпись добавлена.");
        }

        private static void ChangePixel()
        {
            int x = ReadInt("X: "), y = ReadInt("Y: ");
            album.GetSelected().SetPixel(x, y, ReadColor());
            Console.WriteLine($"Пиксель ({x}, {y}) изменён.");
        }

        private static void MakeCollage()
        {
            for (int i = 0; i < album.Photos.Count; i++)
                Console.WriteLine($"{i + 1}. {album.Photos[i]}");
            Picture first = album.Photos[ReadInt("Первое фото: ") - 1];
            Picture second = album.Photos[ReadInt("Второе фото: ") - 1];
            album.Add(Picture.MakeCollage(first, second));
            Console.WriteLine("Создан коллаж: " + album.GetSelected());
        }

        private static void SavePhoto()
        {
            Console.Write("Имя файла (.png): ");
            string path = Console.ReadLine();
            album.GetSelected().Save(path);
            Console.WriteLine("Сохранено в " + Path.GetFullPath(path));
        }
    }
}

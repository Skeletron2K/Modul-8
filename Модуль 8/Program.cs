using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace TaskManager
{
    // Базовый класс для всех элементов календаря
    public abstract class CalendarItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime? ReminderTime { get; set; }
        public bool IsCompleted { get; set; }

        protected CalendarItem(int id, string title, DateTime startDate, DateTime endDate)
        {
            Id = id;
            Title = title;
            StartDate = startDate;
            EndDate = endDate;
            IsCompleted = false;
        }

        public abstract string GetItemType();
        public virtual string GetDetails()
        {
            return $"Название: {Title}\nОписание: {Description}\nДата: {StartDate:dd.MM.yyyy}";
        }
    }

    // Класс для задач
    public class Task : CalendarItem
    {
        public TaskPriority Priority { get; set; }
        public List<string> Tags { get; set; }

        public Task(int id, string title, DateTime dueDate, TaskPriority priority = TaskPriority.Medium)
            : base(id, title, dueDate.Date, dueDate.Date)
        {
            Priority = priority;
            Tags = new List<string>();
        }

        public override string GetItemType() => "Задача";

        public override string GetDetails()
        {
            return base.GetDetails() + $"\nПриоритет: {GetPriorityText()}\nМетки: {string.Join(", ", Tags)}";
        }

        private string GetPriorityText()
        {
            switch (Priority)
            {
                case TaskPriority.Low:
                    return "Низкий";
                case TaskPriority.Medium:
                    return "Средний";
                case TaskPriority.High:
                    return "Высокий";
                case TaskPriority.Critical:
                    return "Критический";
                default:
                    return "Средний";
            }
        }

        public void MarkComplete()
        {
            IsCompleted = true;
            Console.WriteLine($"Задача '{Title}' отмечена как выполненная.");
        }
    }

    // Класс для событий
    public class Event : CalendarItem
    {
        public string Location { get; set; }
        public List<string> Attendees { get; set; }

        public Event(int id, string title, DateTime eventDate, string location = "")
            : base(id, title, eventDate.Date, eventDate.Date)
        {
            Location = location;
            Attendees = new List<string>();
        }

        public override string GetItemType() => "Событие";

        public override string GetDetails()
        {
            return base.GetDetails() + $"\nМесто: {Location}\nУчастники: {string.Join(", ", Attendees)}";
        }
    }

    public enum TaskPriority
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Critical = 3
    }

    public class ReminderService : IDisposable
    {
        private CalendarManager _calendarManager;
        private Timer _timer;
        private bool _disposed = false;

        public ReminderService(CalendarManager calendarManager)
        {
            _calendarManager = calendarManager;
            _timer = new Timer(CheckReminders, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        }

        private void CheckReminders(object state)
        {
            var now = DateTime.Now;
            var items = _calendarManager.GetAllItems();

            foreach (var item in items)
            {
                if (item.ReminderTime.HasValue &&
                    !item.IsCompleted &&
                    item.ReminderTime.Value <= now &&
                    item.ReminderTime.Value > now.AddMinutes(-1))
                {
                    ShowReminder(item);
                }
            }
        }

        private void ShowReminder(CalendarItem item)
        {
            Console.WriteLine($"\n=== НАПОМИНАНИЕ ===\n" +
                            $"Тип: {item.GetItemType()}\n" +
                            $"Название: {item.Title}\n" +
                            $"Время: {DateTime.Now:HH:mm}\n" +
                            $"===================\n");

            Console.Beep(1000, 500);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _timer?.Dispose();
                _disposed = true;
            }
        }
    }

    public class CalendarManager
    {
        private List<CalendarItem> _items;
        private int _nextId;

        public CalendarManager()
        {
            _items = new List<CalendarItem>();
            _nextId = 1;
        }

        public void AddItem(CalendarItem item)
        {
            item.Id = _nextId++;
            _items.Add(item);
            Console.WriteLine($"{item.GetItemType()} '{item.Title}' успешно добавлен.");
        }

        public bool RemoveItem(int id)
        {
            var item = _items.FirstOrDefault(i => i.Id == id);
            if (item != null)
            {
                _items.Remove(item);
                Console.WriteLine($"Элемент '{item.Title}' успешно удален.");
                return true;
            }
            Console.WriteLine($"Элемент с ID {id} не найден.");
            return false;
        }

        public List<CalendarItem> GetItemsForDate(DateTime date)
        {
            return _items.Where(item =>
                item.StartDate.Date == date.Date)
                .OrderBy(item => item.StartDate)
                .ToList();
        }

        public List<CalendarItem> GetUpcomingItems(TimeSpan timeFrame)
        {
            var now = DateTime.Now;
            var future = now.Add(timeFrame);

            return _items.Where(item =>
                !item.IsCompleted &&
                item.StartDate >= now.Date &&
                item.StartDate <= future.Date)
                .OrderBy(item => item.StartDate)
                .ToList();
        }

        public List<Task> GetTasksByPriority(TaskPriority priority)
        {
            return _items.OfType<Task>()
                        .Where(task => task.Priority == priority && !task.IsCompleted)
                        .OrderBy(task => task.StartDate)
                        .ToList();
        }

        public CalendarItem FindItemById(int id)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }

        public List<CalendarItem> GetAllItems()
        {
            return _items;
        }

        public void DisplayItemsForDate(DateTime date)
        {
            var items = GetItemsForDate(date);
            Console.WriteLine($"\nЭлементы на {date:dd.MM.yyyy}:");

            if (!items.Any())
            {
                Console.WriteLine("Элементы не найдены.");
                return;
            }

            foreach (var item in items)
            {
                var status = item.IsCompleted ? "[ВЫПОЛНЕНО]" : "[ОЖИДАЕТ]";
                var type = item.GetItemType();
                Console.WriteLine($"{status} {type} №{item.Id}: {item.Title}");
            }
        }
    }

    public class TaskManagerApp
    {
        private CalendarManager _calendarManager;
        private ReminderService _reminderService;

        public TaskManagerApp()
        {
            _calendarManager = new CalendarManager();
            _reminderService = new ReminderService(_calendarManager);
        }

        public void Run()
        {
            Console.WriteLine("=== Приложение для учета задач и событий ===");

            while (true)
            {
                DisplayMainMenu();
                var choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        AddNewTask();
                        break;
                    case "2":
                        AddNewEvent();
                        break;
                    case "3":
                        ViewCalendar();
                        break;
                    case "4":
                        MarkTaskComplete();
                        break;
                    case "5":
                        SetReminder();
                        break;
                    case "6":
                        ViewUpcomingItems();
                        break;
                    case "7":
                        RemoveItem();
                        break;
                    case "0":
                        Console.WriteLine("До свидания!");
                        _reminderService.Dispose();
                        return;
                    default:
                        Console.WriteLine("Неверный выбор. Пожалуйста, попробуйте снова.");
                        break;
                }
            }
        }

        private void DisplayMainMenu()
        {
            Console.WriteLine("\n=== ГЛАВНОЕ МЕНЮ ===");
            Console.WriteLine("1. Добавить новую задачу");
            Console.WriteLine("2. Добавить новое событие");
            Console.WriteLine("3. Просмотреть календарь");
            Console.WriteLine("4. Отметить задачу как выполненную");
            Console.WriteLine("5. Установить напоминание");
            Console.WriteLine("6. Просмотреть предстоящие элементы");
            Console.WriteLine("7. Удалить элемент");
            Console.WriteLine("0. Выход");
            Console.Write("Выберите опцию: ");
        }

        private void AddNewTask()
        {
            try
            {
                Console.Write("Введите название задачи: ");
                var title = Console.ReadLine();

                Console.Write("Введите описание задачи: ");
                var description = Console.ReadLine();

                var dueDate = GetDateInput("Введите срок выполнения (гггг-ММ-дд): ");

                Console.WriteLine("Выберите приоритет (0-Низкий, 1-Средний, 2-Высокий, 3-Критический): ");
                var priorityInput = Console.ReadLine();
                TaskPriority priority;

                if (Enum.TryParse<TaskPriority>(priorityInput, out var p))
                {
                    priority = p;
                }
                else
                {
                    priority = TaskPriority.Medium;
                }

                var task = new Task(0, title, dueDate, priority)
                {
                    Description = description
                };

                _calendarManager.AddItem(task);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении задачи: {ex.Message}");
            }
        }

        private void AddNewEvent()
        {
            try
            {
                Console.Write("Введите название события: ");
                var title = Console.ReadLine();

                Console.Write("Введите описание события: ");
                var description = Console.ReadLine();

                var eventDate = GetDateInput("Введите дату события (гггг-ММ-дд): ");

                Console.Write("Введите место проведения: ");
                var location = Console.ReadLine();

                var eventItem = new Event(0, title, eventDate, location)
                {
                    Description = description
                };

                _calendarManager.AddItem(eventItem);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении события: {ex.Message}");
            }
        }

        private DateTime GetDateInput(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                var input = Console.ReadLine();

                if (DateTime.TryParseExact(input, "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
                {
                    return result;
                }

                Console.WriteLine("Неверный формат даты. Пожалуйста, используйте формат гггг-ММ-дд.");
            }
        }

        private DateTime GetDateTimeInput(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                var input = Console.ReadLine();

                if (DateTime.TryParseExact(input, "yyyy-MM-dd HH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
                {
                    return result;
                }

                Console.WriteLine("Неверный формат даты. Пожалуйста, используйте формат гггг-ММ-дд ЧЧ:мм.");
            }
        }

        private void ViewCalendar()
        {
            Console.Write("Введите дату для просмотра (гггг-ММ-дд) или нажмите Enter для сегодняшней даты: ");
            var input = Console.ReadLine();

            DateTime date;
            if (string.IsNullOrEmpty(input))
            {
                date = DateTime.Today;
            }
            else
            {
                if (!DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out date))
                {
                    Console.WriteLine("Неверный формат даты. Показываю сегодняшние элементы.");
                    date = DateTime.Today;
                }
            }

            _calendarManager.DisplayItemsForDate(date);
        }

        private void MarkTaskComplete()
        {
            _calendarManager.DisplayItemsForDate(DateTime.Today);

            Console.Write("Введите ID задачи для отметки как выполненной: ");
            if (int.TryParse(Console.ReadLine(), out var taskId))
            {
                var item = _calendarManager.FindItemById(taskId);
                if (item is Task task)
                {
                    task.MarkComplete();
                }
                else
                {
                    Console.WriteLine("Задача не найдена или ID не принадлежит задаче.");
                }
            }
            else
            {
                Console.WriteLine("Неверный ID задачи.");
            }
        }

        private void SetReminder()
        {
            _calendarManager.DisplayItemsForDate(DateTime.Today);

            Console.Write("Введите ID элемента для установки напоминания: ");
            if (int.TryParse(Console.ReadLine(), out var itemId))
            {
                var item = _calendarManager.FindItemById(itemId);
                if (item != null)
                {
                    var reminderTime = GetDateTimeInput("Введите время напоминания (гггг-ММ-дд ЧЧ:мм): ");
                    item.ReminderTime = reminderTime;
                    Console.WriteLine($"Напоминание установлено на {reminderTime:dd.MM.yyyy HH:mm}");
                }
                else
                {
                    Console.WriteLine("Элемент не найден.");
                }
            }
            else
            {
                Console.WriteLine("Неверный ID элемента.");
            }
        }

        private void ViewUpcomingItems()
        {
            Console.Write("Просмотреть предстоящие элементы за сколько дней? ");
            if (int.TryParse(Console.ReadLine(), out var days) && days > 0)
            {
                var upcoming = _calendarManager.GetUpcomingItems(TimeSpan.FromDays(days));
                Console.WriteLine($"\nПредстоящие элементы в ближайшие {days} дней:");

                if (!upcoming.Any())
                {
                    Console.WriteLine("Предстоящие элементы не найдены.");
                    return;
                }

                foreach (var item in upcoming)
                {
                    var type = item.GetItemType();
                    var status = item.IsCompleted ? "Выполнено" : "Ожидает";
                    Console.WriteLine($"{type}: {item.Title} - {item.StartDate:dd.MM.yyyy} ({status})");
                }
            }
            else
            {
                Console.WriteLine("Неверное количество дней.");
            }
        }

        private void RemoveItem()
        {
            _calendarManager.DisplayItemsForDate(DateTime.Today);

            Console.Write("Введите ID элемента для удаления: ");
            if (int.TryParse(Console.ReadLine(), out var itemId))
            {
                _calendarManager.RemoveItem(itemId);
            }
            else
            {
                Console.WriteLine("Неверный ID элемента.");
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            try
            {
                var app = new TaskManagerApp();
                app.Run();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Критическая ошибка: {ex.Message}");
                Console.WriteLine("Нажмите любую клавишу для выхода...");
                Console.ReadKey();
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.IO;

namespace MonitoringSystem
{

    // ДАННЫЕ (MetricData)

    public class MetricData
    {
        public string MetricName { get; }
        public double Value { get; }
        public double Threshold { get; }
        public DateTime Timestamp { get; }

        public MetricData(string name, double val, double limit)
        {
            MetricName = name;
            Value = val;
            Threshold = limit;
            Timestamp = DateTime.Now;
        }

        public override string ToString() => $"Метрика: {MetricName}, Значение: {Value} (Порог: {Threshold})";
    }

    public class MetricEventArgs : EventArgs
    {
        public string EventType { get; }
        public MetricData Data { get; }

        public MetricEventArgs(string type, MetricData data)
        {
            EventType = type;
            Data = data;
        }
    }


    // ПАТТЕРН "СТРАТЕГИЯ" (Форматирование)

    public interface IFormatStrategy
    {
        string Format(string eventType, MetricData data);
    }

    public class TextFormatStrategy : IFormatStrategy
    {
        public string Format(string eventType, MetricData data) =>
            $"[{data.Timestamp:HH:mm:ss}] {eventType}: {data.MetricName} достигла {data.Value}";
    }

    public class JsonFormatStrategy : IFormatStrategy
    {
        public string Format(string eventType, MetricData data) =>
            $"{{\"time\":\"{data.Timestamp:O}\", \"event\":\"{eventType}\", \"value\":{data.Value}}}";
    }


    // ПАТТЕРН "ШАБЛОННЫЙ МЕТОД" (Обработка события)

    public abstract class EventHandlerBase
    {
        protected IFormatStrategy _formatStrategy;

        protected EventHandlerBase(IFormatStrategy strategy)
        {
            _formatStrategy = strategy;
        }

        public void SetStrategy(IFormatStrategy strategy) => _formatStrategy = strategy;

        // Это и есть ШАБЛОННЫЙ МЕТОД
        public void ProcessEvent(MetricEventArgs e)
        {
            string formattedMessage = _formatStrategy.Format(e.EventType, e.Data);
            SendMessage(formattedMessage);
            LogResult(e.EventType);
        }

        // Шаги, которые переопределяют наследники
        protected abstract void SendMessage(string message);

        protected virtual void LogResult(string type)
        {
            // Базовая реализация (крючок)
            Console.WriteLine($"[Система]: Событие {type} обработано.");
        }
    }

    // Конкретный обработчик: Консоль
    public class ConsoleHandler : EventHandlerBase
    {
        public ConsoleHandler(IFormatStrategy strategy) : base(strategy) { }

        protected override void SendMessage(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"[КОНСОЛЬНОЕ ОПОВЕЩЕНИЕ]: {message}");
            Console.ResetColor();
        }
    }

    // Конкретный обработчик: Файл
    public class FileHandler : EventHandlerBase
    {
        private string _filePath = "log.txt";
        public FileHandler(IFormatStrategy strategy) : base(strategy) { }

        protected override void SendMessage(string message)
        {
            File.AppendAllText(_filePath, message + Environment.NewLine);
            Console.WriteLine($"[ФАЙЛ]: Сообщение записано в {_filePath}");
        }
    }

    // ПАТТЕРН "НАБЛЮДАТЕЛЬ" (Издатель)

    public delegate void MetricEventHandler(MetricEventArgs e);

    public class EventMonitor
    {
        // Событие, на которое будут подписываться обработчики
        public event MetricEventHandler? OnMetricExceeded;

        public void CheckMetric(string name, double value, double threshold)
        {
            Console.WriteLine($"Проверка {name}: {value}...");
            if (value > threshold)
            {
                var data = new MetricData(name, value, threshold);
                var args = new MetricEventArgs(name + "_Критический_Уровень", data);

                // Уведомляем всех подписчиков
                OnMetricExceeded?.Invoke(args);
            }
        }
    }

    // ОСНОВНАЯ ПРОГРАММА

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // 1. Создаем монитор (Издатель)
            EventMonitor monitor = new EventMonitor();

            // 2. Создаем обработчики с разными стратегиями
            var consoleHandler = new ConsoleHandler(new TextFormatStrategy());
            var fileHandler = new FileHandler(new JsonFormatStrategy());

            // 3. Подписываем обработчики на события (Наблюдатель)
            // Используем метод ProcessEvent как обработчик
            monitor.OnMetricExceeded += consoleHandler.ProcessEvent;
            monitor.OnMetricExceeded += fileHandler.ProcessEvent;

            // 4. Имитация работы системы
            Console.WriteLine("--- Запуск системы мониторинга ---");

            monitor.CheckMetric("CPU", 45.0, 80.0); // Все ок
            monitor.CheckMetric("RAM", 92.5, 90.0); // Превышение!

            Console.WriteLine("\n--- Смена стратегии для консоли на JSON ---");
            consoleHandler.SetStrategy(new JsonFormatStrategy());

            monitor.CheckMetric("Network", 500.0, 100.0); // Превышение!

            Console.WriteLine("\nРабота завершена. Нажмите любую клавишу...");
            Console.ReadKey();
        }
    }
}
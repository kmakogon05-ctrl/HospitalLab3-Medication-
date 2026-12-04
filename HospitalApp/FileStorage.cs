namespace HospitalApp;

public class FileStorage : IStorage //запис і читання у файл, реалізація інтерфейсу IStorage
{
    private readonly IAppLogger _log;

    public FileStorage(IAppLogger log) => _log = log;

    public bool Save(string path, string content) //зберігає сформований звіт стану лікарні у report.txt
    {
        try
        {
            File.WriteAllText(path, content);
            _log.Info(nameof(FileStorage), $"Записано файл {path}.");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(nameof(FileStorage), $"Не вдалося записати {path}", ex);
            return false;
        }
    }

    public IReadOnlyList<string> ReadLines(string path) // зчитує текстовий файл patients.txt, де кожен рядок має формат Ім'я;Діагноз;Пріоритет;Спеціальність
    {
        if (!File.Exists(path))
        {
            _log.Warn(nameof(FileStorage), $"Файл {path} не знайдено.");
            return Array.Empty<string>();
        }
        try
        {
            var lines = File.ReadAllLines(path);
            _log.Info(nameof(FileStorage), $"Прочитано {lines.Length} рядків із {path}.");
            return lines;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _log.Error(nameof(FileStorage), $"Не вдалося прочитати {path}", ex);
            return Array.Empty<string>();
        }
    }
}

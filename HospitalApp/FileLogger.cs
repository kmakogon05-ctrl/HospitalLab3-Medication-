namespace HospitalApp;

public class FileLogger : IAppLogger //дописує  у файл hospital_app.log
{
    private readonly string _path;
    private readonly object _lock = new();

    public FileLogger(string path)
    {
        _path = path;
        Append($"=== Лог запущено: {DateTime.Now:yyyy-MM-dd HH:mm:ss} ===");
    }

    public void Info(string source, string message) => Write("INFO", source, message);
    public void Warn(string source, string message) => Write("WARN", source, message);
    public void Error(string source, string message, Exception? ex = null) =>
        Write("ERROR", source, ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

    private void Write(string level, string source, string message) =>
        Append($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] [{source}] {message.Replace("\n", " ")}");

    private void Append(string line)
    {
        try
        {
            lock (_lock) File.AppendAllText(_path, line + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // логер не має валити програму, якщо файл недоступний
        }
    }
}

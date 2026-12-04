using HospitalApp;

namespace HospitalApp.Tests;

/// <summary>Підміна IAppLogger для тестів: зберігає повідомлення в пам'яті.</summary>
public class FakeLogger : IAppLogger // перевіряє, що FileStorage та FileLogger працюють правильно
{
    public List<string> Lines { get; } = new();
    public void Info(string source, string message) => Lines.Add($"INFO {source} {message}");
    public void Warn(string source, string message) => Lines.Add($"WARN {source} {message}");
    public void Error(string source, string message, Exception? ex = null) => Lines.Add($"ERROR {source} {message}");
}

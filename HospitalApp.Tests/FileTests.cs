using HospitalApp;

namespace HospitalApp.Tests;

public class FileTests : IDisposable // перевіряє, що FileStorage та FileLogger працюють правильно
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "hospital_tests_" + Guid.NewGuid().ToString("N")); // тимчасова папка для тестових файлів

    public FileTests() => Directory.CreateDirectory(_dir);

    public void Dispose() => Directory.Delete(_dir, true);

    [Fact] // перевіряє, що FileStorage зберігає і читає рядки
    public void FileStorage_SaveThenRead_ReturnsSameLines()
    {
        var storage = new FileStorage(new FakeLogger());
        var path = Path.Combine(_dir, "data.txt");

        Assert.True(storage.Save(path, "рядок 1\nрядок 2"));
        var lines = storage.ReadLines(path);

        Assert.Equal(new[] { "рядок 1", "рядок 2" }, lines);
    }

    [Fact] // перевіряє, що FileStorage повертає порожній список для відсутнього файлу  
    public void FileStorage_MissingFile_ReturnsEmptyAndWarns()
    {
        var log = new FakeLogger();
        var storage = new FileStorage(log);

        var lines = storage.ReadLines(Path.Combine(_dir, "немає.txt"));

        Assert.Empty(lines);
        Assert.Contains(log.Lines, l => l.StartsWith("WARN"));
    }

    [Fact] // перевіряє, що FileStorage не викидає виняток при недоступному шляху, а повертає false
    public void FileStorage_InvalidPath_ReturnsFalseInsteadOfThrowing()
    {
        var log = new FakeLogger();
        var storage = new FileStorage(log);

        var ok = storage.Save(Path.Combine(_dir, "нема_папки", "x.txt"), "дані");

        Assert.False(ok);
        Assert.Contains(log.Lines, l => l.StartsWith("ERROR"));
    }

    [Fact] // перевіряє, що FileLogger записує повідомлення у файл
    public void FileLogger_WritesLevelSourceAndMessage()
    {
        var path = Path.Combine(_dir, "test.log");
        IAppLogger logger = new FileLogger(path);

        logger.Info("Test", "привіт");
        logger.Warn("Test", "увага");

        var text = File.ReadAllText(path);
        Assert.Contains("[INFO] [Test] привіт", text);
        Assert.Contains("[WARN] [Test] увага", text);
    }
}

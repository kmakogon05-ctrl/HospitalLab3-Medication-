namespace HospitalApp;

/// <summary>Логування (реалізація — запис у файл).</summary>
public interface IAppLogger // інтерфейс для логування, реалізація може бути різною (файл, база даних, консоль)
{
    void Info(string source, string message); 
    void Warn(string source, string message);
    void Error(string source, string message, Exception? ex = null);
}

/// <summary>Робота з файлами: запис і читання.</summary>
public interface IStorage // інтерфейс для роботи з файлами, реалізація може бути різною (локальний файл, хмарне сховище)
{
    bool Save(string path, string content); 
    IReadOnlyList<string> ReadLines(string path); //зчитує текст файлу
}

/// <summary>Головний сервіс лікарні (його використовують і консоль, і веб).</summary>
public interface IHospital
{
    object Sync { get; } //об’єкт для синхронізації доступу до лікарні з різних потоків
    string Name { get; }
    IReadOnlyList<Doctor> Doctors { get; } 
    IReadOnlyList<Ward> Wards { get; }
    IReadOnlyList<Patient> Queue { get; }
    IReadOnlyList<string> Discharged { get; } //виписані пацієнти (для звіту)
    IReadOnlyList<string> History { get; } //повна історія подій лікарні
    IReadOnlyList<Medication> PharmacyItems { get; } //наявні препарати в аптеці

    string HireDoctor(string name, Specialty specialty, int experience = 1, string room = "101");
    string Admit(string name, string diagnosis, int priority, Specialty specialty);
    string Discharge(string name, string? medications = null); //призначення ліків
    string BuyMedication(string buyerName, string medicationName, int quantity); //покупка ліків в аптеці
    string ImportFromFile(string path = "patients.txt"); //пакетний імпорт пацієнтів із файлу
    string BuildReport();
}
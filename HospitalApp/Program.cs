using System.Text;
using System.Text.Json;
using HospitalApp;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

const string Url = "http://localhost:5000";

// ---------- Dependency Injection: реєстрація сервісів ----------
var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();                 // у консоль — тільки меню, логи йдуть у файл
builder.WebHost.UseUrls(Url);

builder.Services.AddSingleton<IAppLogger>(_ => new FileLogger("hospital_app.log")); // логування у файл hospital_app.log
builder.Services.AddSingleton<IStorage, FileStorage>(); // Dependency Injection для файлового сховища
builder.Services.AddSingleton<Doctor>(new Therapist("Петренко", 12, "101"));
builder.Services.AddSingleton<Doctor>(new Therapist("Мельник", 7, "102"));
builder.Services.AddSingleton<Doctor>(new Surgeon("Коваль", 15, "201"));
builder.Services.AddSingleton<Doctor>(new Surgeon("Бондар", 9, "202"));
builder.Services.AddSingleton<Doctor>(new Pediatrician("Савченко", 10, "301"));
builder.Services.AddSingleton<Doctor>(new Cardiologist("Ткаченко", 14, "302"));
builder.Services.AddSingleton<Doctor>(new Neurologist("Кравчук", 8, "303"));
builder.Services.AddSingleton(new Ward(1, WardType.Intensive, 1));
builder.Services.AddSingleton(new Ward(2, WardType.Intensive, 1));
builder.Services.AddSingleton(new Ward(3, WardType.General, 2));
builder.Services.AddSingleton(new Ward(4, WardType.General, 2));

// Передаємо IStorage у Hospital, щоб увімкнути ImportFromFile та автозбереження в hospital_state.json
builder.Services.AddSingleton<IHospital>(sp => new Hospital(
    sp.GetRequiredService<IAppLogger>(),
    sp.GetServices<Doctor>(),
    sp.GetServices<Ward>(),
    sp.GetRequiredService<IStorage>()));

var app = builder.Build();
var hospital = app.Services.GetRequiredService<IHospital>();
var log = app.Services.GetRequiredService<IAppLogger>();
var storage = app.Services.GetRequiredService<IStorage>();

// ---------- Веб-частина: клієнт (wwwroot/index.html) шле запити на ці адреси ----------
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/state", () => HandleAsync(() => Task.FromResult(BuildState())));

app.MapPost("/api/patients", (HttpRequest req) => HandleAsync(async () =>
{
    var body = await ReadBody(req);
    var message = hospital.Admit(Get(body, "name"), Get(body, "diagnosis"),
        ParsePriority(Get(body, "priority")), ParseSpecialty(Get(body, "specialty")));
    return new { message, state = BuildState() };
}));

app.MapPost("/api/discharge", (HttpRequest req) => HandleAsync(async () =>
{
    var body = await ReadBody(req);
    var message = hospital.Discharge(Get(body, "name"), Get(body, "medications"));
    return new { message, state = BuildState() };
}));

app.MapPost("/api/doctors", (HttpRequest req) => HandleAsync(async () =>
{
    var body = await ReadBody(req);
    var expRaw = Get(body, "experience");
    var experience = string.IsNullOrWhiteSpace(expRaw)
        ? 1
        : int.TryParse(expRaw, out var e) && e >= 0 ? e : throw new ArgumentException("Стаж має бути невід'ємним числом.");
    var roomRaw = Get(body, "room");
    var room = string.IsNullOrWhiteSpace(roomRaw) ? "101" : roomRaw.Trim();

    var message = hospital.HireDoctor(Get(body, "name"), ParseSpecialty(Get(body, "specialty")), experience, room);
    return new { message, state = BuildState() };
}));

app.MapPost("/api/pharmacy/buy", (HttpRequest req) => HandleAsync(async () =>
{
    var body = await ReadBody(req);
    var qtyRaw = Get(body, "quantity");
    var qty = int.TryParse(qtyRaw, out var q) ? q : throw new ArgumentException("Кількість упаковок має бути цілим числом.");
    var message = hospital.BuyMedication(Get(body, "buyer"), Get(body, "medication"), qty);
    return new { message, state = BuildState() };
}));

app.MapPost("/api/import", () => HandleAsync(() =>
{
    var message = hospital.ImportFromFile("patients.txt");
    storage.Save("import_result.txt", message);
    return Task.FromResult<object>(new { message, state = BuildState() });
}));

app.MapPost("/api/report", () => HandleAsync(() =>
{
    var report = hospital.BuildReport();
    var saved = storage.Save("report.txt", report);
    var message = (saved ? "Звіт збережено у файл report.txt.\n\n" : "Не вдалося записати report.txt.\n\n") + report;
    return Task.FromResult<object>(new { message, state = BuildState() });
}));

await app.StartAsync(); // запуск веб-сервера у фоновому потоці, далі йде консольне меню
log.Info("Program", "Старт системи прийому пацієнтів.");
Console.WriteLine("=== Лікарня: система прийому пацієнтів ===");
Console.WriteLine($"Веб-інтерфейс: {Url}");

RunMenu();

await app.StopAsync();
log.Info("Program", "Роботу системи успішно завершено.");
return;

// ======================= допоміжні функції =======================

async Task<IResult> HandleAsync<T>(Func<Task<T>> action) where T : notnull
{
    try
    {
        return Results.Ok(await action());
    }
    catch (KeyNotFoundException ex)
    {
        log.Warn("Web", ex.Message);
        return Results.NotFound(new { error = ex.Message });
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
    {
        log.Warn("Web", ex.Message);
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (Exception ex)
    {
        log.Error("Web", "Непередбачена помилка запиту", ex);
        return Results.Problem("Внутрішня помилка сервера.");
    }
}

async Task<Dictionary<string, string>> ReadBody(HttpRequest req)
{
    try
    {
        return await req.ReadFromJsonAsync<Dictionary<string, string>>() ?? new();
    }
    catch (JsonException)
    {
        throw new ArgumentException("Некоректний JSON у запиті.");
    }
}

string Get(Dictionary<string, string> body, string key) =>
    body.TryGetValue(key, out var value) ? value ?? "" : "";

int ParsePriority(string? s) =>
    int.TryParse(s, out var p) ? p : throw new ArgumentException("Пріоритет має бути числом від 1 до 4.");

Specialty ParseSpecialty(string? s) => (s ?? "").Trim().ToLowerInvariant() switch
{
    "терапевт" or "therapist" or "1" => Specialty.Therapist,
    "хірург" or "surgeon" or "2" => Specialty.Surgeon,
    "педіатр" or "pediatrician" or "3" => Specialty.Pediatrician,
    "кардіолог" or "cardiologist" or "4" => Specialty.Cardiologist,
    "невролог" or "neurologist" or "5" => Specialty.Neurologist,
    _ => throw new ArgumentException("Спеціальність: терапевт, хірург, педіатр, кардіолог або невролог.")
};

object BuildState()
{
    lock (hospital.Sync)
    {
        return new
        {
            hospital = hospital.Name,
            wards = hospital.Wards.Select(w => new
            {
                number = w.Number,
                type = w.TypeName,
                capacity = w.Capacity,
                patients = w.Patients.Select(p => new { name = p.Name, diagnosis = p.Diagnosis, priority = p.Priority }).ToList()
            }).ToList(),
            queue = hospital.Queue.Select(p => new { name = p.Name, diagnosis = p.Diagnosis, priority = p.Priority }).ToList(),
            doctors = hospital.Doctors.Select(d => d.Describe()).ToList(),
            discharged = hospital.Discharged.ToList(),
            history = hospital.History.ToList(),
            pharmacy = hospital.PharmacyItems.Select(m => new
            {
                name = m.Name,
                price = m.Price,
                stock = m.Stock,
                label = m.Describe()
            }).ToList()
        };
    }
}

// ======================= консольне меню =======================

void RunMenu()
{
    while (true)
    {
        Console.WriteLine("\nМеню:\n  1. Додати пацієнта\n  2. Показати палати\n  3. Показати чергу очікування" +
                          "\n  4. Виписати пацієнта\n  5. Звіт (і запис у report.txt)" +
                          "\n  6. Імпорт пацієнтів із patients.txt\n  7. Найняти лікаря\n  8. Купити ліки в аптеці\n  0. Вихід");
        Console.Write("Ваш вибір: ");
        var choice = Console.ReadLine();
        if (choice == null) return;

        try
        {
            switch (choice.Trim())
            {
                case "1": AddPatient(); break;
                case "2": ShowWards(); break;
                case "3": ShowQueue(); break;
                case "4": DischargePatient(); break;
                case "5": MakeReport(); break;
                case "6": ImportPatients(); break;
                case "7": HireNewDoctor(); break;
                case "8": BuyMedicine(); break;
                case "0": return;
                default: Console.WriteLine("Невідомий пункт меню."); break;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException or InvalidOperationException)
        {
            log.Warn("Menu", ex.Message);
            Console.WriteLine("Помилка: " + ex.Message);
        }
        catch (Exception ex)
        {
            log.Error("Menu", "Непередбачена помилка", ex);
            Console.WriteLine("Непередбачена помилка, деталі в hospital_app.log.");
        }
    }
}

string Ask(string prompt)
{
    Console.Write(prompt);
    return Console.ReadLine() ?? "";
}

void AddPatient()
{
    var name = Ask("Ім'я: ");
    var diagnosis = Ask("Діагноз: ");
    var priority = ParsePriority(Ask("Пріоритет (1 — критичний ... 4 — легкий): "));
    var specialty = ParseSpecialty(Ask("Лікар (терапевт/хірург/педіатр/кардіолог/невролог): "));
    Console.WriteLine(hospital.Admit(name, diagnosis, priority, specialty));
}

void HireNewDoctor()
{
    var name = Ask("Прізвище та ім'я лікаря: ");
    var specialty = ParseSpecialty(Ask("Спеціальність (терапевт/хірург/педіатр/кардіолог/невролог): "));
    var expRaw = Ask("Стаж (років): ");
    var experience = int.TryParse(expRaw, out var e) && e >= 0 ? e : throw new ArgumentException("Стаж має бути невід'ємним числом.");
    var room = Ask("Кабінет: ");
    Console.WriteLine(hospital.HireDoctor(name, specialty, experience, room));
}

void ShowWards()
{
    lock (hospital.Sync)
        foreach (var w in hospital.Wards) Console.WriteLine(w.Describe());
}

void ShowQueue()
{
    lock (hospital.Sync)
    {
        Console.WriteLine($"Черга очікування ({hospital.Queue.Count}):");
        for (int i = 0; i < hospital.Queue.Count; i++)
            Console.WriteLine($"  {i + 1}. {hospital.Queue[i].Describe()}");
    }
}

void DischargePatient()
{
    ShowWards();
    var name = Ask("Ім'я пацієнта, якого виписати: ");
    var meds = Ask("Призначені ліки (Enter — стандартне призначення лікаря): ");
    Console.WriteLine(hospital.Discharge(name, meds));
}

void BuyMedicine()
{
    lock (hospital.Sync)
    {
        Console.WriteLine("Асортимент аптеки:");
        foreach (var m in hospital.PharmacyItems) Console.WriteLine("  " + m.Describe());
    }
    var buyer = Ask("Ім'я покупця: ");
    var med = Ask("Назва препарату: ");
    var qty = int.TryParse(Ask("Кількість упаковок: "), out var q) ? q : throw new ArgumentException("Кількість має бути цілим числом.");
    Console.WriteLine(hospital.BuyMedication(buyer, med, qty));
}

void MakeReport()
{
    var report = hospital.BuildReport();
    Console.WriteLine(report);
    Console.WriteLine(storage.Save("report.txt", report) ? "Звіт записано у report.txt." : "Не вдалося записати report.txt.");
}

void ImportPatients()
{
    var result = hospital.ImportFromFile("patients.txt");
    Console.WriteLine(result);
    storage.Save("import_result.txt", result);
}
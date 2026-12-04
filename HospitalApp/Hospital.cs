using System.Text;
using System.Text.Json;

namespace HospitalApp;

public class Hospital : IHospital // головний сервіс лікарні, реалізація інтерфейсу IHospital
{
    private const string Src = nameof(Hospital);
    private const string StateFile = "hospital_state.json";

    private readonly IAppLogger _log;
    private readonly IStorage? _storage;
    private readonly bool _persistToFile;
    private readonly List<Doctor> _doctors;
    private readonly List<Ward> _wards;
    private readonly List<Patient> _queue = new();
    private readonly List<string> _discharged = new(); // для звіту
    private readonly List<string> _history = new(); // повна історія подій лікарні
    private readonly Pharmacy _pharmacy = new(new[]
    {
        new Medication("Парацетамол 500 мг", 48.00m, 20),
        new Medication("Ібупрофен 400 мг", 85.50m, 15),
        new Medication("Кардіомагніл 75 мг", 142.00m, 10),
        new Medication("Магній B6", 195.00m, 8),
        new Medication("Нурофен дитячий", 160.00m, 12)
    });
    private int _nextId = 1;

    public object Sync { get; } = new();
    public string Name => "Міська лікарня";
    public IReadOnlyList<Doctor> Doctors => _doctors; // інкапсуляція: інші класи бачать список, але не можуть змінювати
    public IReadOnlyList<Ward> Wards => _wards;
    public IReadOnlyList<Patient> Queue => _queue;
    public IReadOnlyList<string> Discharged => _discharged;
    public IReadOnlyList<string> History => _history;
    public IReadOnlyList<Medication> PharmacyItems => _pharmacy.Items;

    // Конструктор на 3 параметри (збережено для сумісності з юніт-тестами без запису на диск)
    public Hospital(IAppLogger log, IEnumerable<Doctor> doctors, IEnumerable<Ward> wards)
        : this(log, doctors, wards, storage: null, persistToFile: false)
    {
    }

    // Основний конструктор із підтримкою файлового сховища та автозбереження стану для DI
    public Hospital(IAppLogger log, IEnumerable<Doctor> doctors, IEnumerable<Ward> wards, IStorage? storage, bool persistToFile = true)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _storage = storage;
        _persistToFile = persistToFile;
        _doctors = (doctors ?? throw new ArgumentNullException(nameof(doctors))).ToList();
        _wards = (wards ?? throw new ArgumentNullException(nameof(wards))).ToList();

        if (_doctors.Count == 0 || _wards.Count == 0)
            throw new ArgumentException("Лікарні потрібен хоча б один лікар і одна палата.");

        if (!_persistToFile || !LoadState())
        {
            _log.Info(Src, $"Лікарню створено: лікарів {_doctors.Count}, палат {_wards.Count}.");
            RecordHistory($"Систему лікарні ініціалізовано (лікарів: {_doctors.Count}, палат: {_wards.Count}).");
            SaveState();
        }
    }

    public string HireDoctor(string name, Specialty specialty, int experience = 1, string room = "101") // приймає на роботу лікаря
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я лікаря не може бути порожнім.");

        lock (Sync) // блокування для потокобезпечності
        {
            name = name.Trim();
            Doctor doctor = specialty switch
            {
                Specialty.Therapist => new Therapist(name, experience, room),
                Specialty.Surgeon => new Surgeon(name, experience, room),
                Specialty.Pediatrician => new Pediatrician(name, experience, room),
                Specialty.Cardiologist => new Cardiologist(name, experience, room),
                Specialty.Neurologist => new Neurologist(name, experience, room),
                _ => throw new ArgumentException($"Невідома спеціальність: {specialty}.")
            };

            _doctors.Add(doctor);
            _log.Info(Src, $"Прийнято на роботу лікаря: {doctor.Describe()}.");
            RecordHistory($"Найм лікаря: {doctor.Describe()}.");
            SaveState();
            return $"На роботу прийнято лікаря: {doctor.Describe()}.";
        }
    }

    public string Admit(string name, string diagnosis, int priority, Specialty specialty) // розподіл за пріоритетом
    {
        lock (Sync)
        {
            var patient = new Patient(_nextId, name, diagnosis, priority, specialty);
            _nextId++;
            _log.Info(Src, $"Зареєстровано пацієнта #{patient.Id}: {patient.Describe()}");

            var doctor = _doctors.Where(d => d.Specialty == specialty)
                                 .OrderBy(d => d.PatientsTreated)
                                 .FirstOrDefault()
                         ?? throw new InvalidOperationException($"Немає лікаря зі спеціальністю {specialty}.");
            var exam = doctor.Examine(patient);
            doctor.RegisterVisit();
            _log.Info(Src, $"Лікар {doctor.Name} оглянув пацієнта {patient.Name}.");

            if (patient.IsCritical())
                _log.Warn(Src, $"Критичний пацієнт {patient.Name}: {patient.Diagnosis}.");

            if (!patient.NeedsWard())
            {
                var prescribed = GetDefaultPrescription(specialty);
                _discharged.Add(patient.Name);
                _log.Info(Src, $"Амбулаторний прийом завершено для {patient.Name}.");
                RecordHistory($"Амбулаторний прийом: {patient.Name} (лікар {doctor.Name} призначив: {prescribed}).");
                SaveState();
                return $"{exam}\nПалата не потрібна: пацієнта відправлено додому (ліки: {prescribed}).";
            }

            var ward = _wards.FirstOrDefault(w => w.Type == RequiredType(patient) && !w.IsFull);
            if (ward != null && ward.TryAdmit(patient))
            {
                _log.Info(Src, $"Пацієнта {patient.Name} розміщено в палаті №{ward.Number}.");
                RecordHistory($"Госпіталізація: {patient.Name} ({patient.Diagnosis}) → палата №{ward.Number}, лікар {doctor.Name}.");
                SaveState();
                return $"{exam}\nПокладено в палату №{ward.Number} ({ward.TypeName}).";
            }

            _queue.Add(patient);
            _queue.Sort((a, b) => a.Priority != b.Priority ? a.Priority.CompareTo(b.Priority) : a.Id.CompareTo(b.Id));
            var position = _queue.IndexOf(patient) + 1;
            _log.Warn(Src, $"Вільних місць немає: {patient.Name} у черзі, позиція {position}.");
            RecordHistory($"Черга очікування: {patient.Name} ({patient.Diagnosis}, пріоритет {patient.Priority}) — позиція {position}.");
            SaveState();
            return $"{exam}\nВільних місць немає: пацієнта поставлено в чергу, позиція {position}.";
        }
    }

    public string Discharge(string name, string? medications = null) // виписка пацієнта з палати, призначення ліків
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я пацієнта не може бути порожнім.");

        lock (Sync)
        {
            name = name.Trim();
            if (_queue.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                _log.Warn(Src, $"Спроба виписати пацієнта {name}, який у черзі.");
                return $"«{name}» ще чекає в черзі й не лежить у палаті, виписувати нікого.";
            }

            foreach (var ward in _wards)
            {
                var patient = ward.Discharge(name);
                if (patient == null) continue;

                var doctor = _doctors.FirstOrDefault(d => d.Specialty == patient.Specialty) ?? _doctors.First();
                var prescribed = string.IsNullOrWhiteSpace(medications)
                    ? GetDefaultPrescription(patient.Specialty)
                    : medications.Trim();

                var record = $"{patient.Name} (лікар {doctor.Name} призначив: {prescribed})";
                _discharged.Add(record);

                _log.Info(Src, $"Виписано пацієнта {patient.Name} із палати №{ward.Number}. Лікар {doctor.Name} призначив: {prescribed}.");
                RecordHistory($"Виписка з палати №{ward.Number}: {record}.");
                var message = $"Виписано {patient.Name} із палати №{ward.Number}.\nЛікар {doctor.Name} призначив ліки: {prescribed}.";

                var next = _queue.FirstOrDefault(p => RequiredType(p) == ward.Type);
                if (next != null && ward.TryAdmit(next))
                {
                    _queue.Remove(next);
                    _log.Info(Src, $"Пацієнта {next.Name} переведено з черги в палату №{ward.Number}.");
                    RecordHistory($"Автопереведення з черги: {next.Name} → палата №{ward.Number}.");
                    message += $"\nНа його місце з черги переведено: {next.Name}.";
                }

                SaveState();
                return message;
            }

            _log.Warn(Src, $"Пацієнта «{name}» не знайдено в жодній палаті.");
            throw new KeyNotFoundException($"Пацієнта «{name}» не знайдено в жодній палаті.");
        }
    }

    public string BuyMedication(string buyerName, string medicationName, int quantity) // покупка ліків в аптеці
    {
        lock (Sync)
        {
            try
            {
                var result = _pharmacy.Buy(buyerName, medicationName, quantity);
                _log.Info(Src, $"Аптека: {result}");
                RecordHistory($"Аптека: {result}");

                var med = _pharmacy.Items.FirstOrDefault(m =>
                    string.Equals(m.Name, medicationName.Trim(), StringComparison.OrdinalIgnoreCase));
                if (med != null && med.Stock <= 2)
                    _log.Warn(Src, $"Аптека: критично малий залишок «{med.Name}» ({med.Stock} шт.).");

                SaveState();
                return result;
            }
            catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException or InvalidOperationException)
            {
                _log.Warn(Src, $"Аптека (відмова): {ex.Message}");
                throw;
            }
        }
    }

    public string ImportFromFile(string path = "patients.txt") // пакетний імпорт пацієнтів із файлу
    {
        if (_storage == null)
            throw new InvalidOperationException("Файлове сховище не підключено.");

        var lines = _storage.ReadLines(path);
        if (lines.Count == 0)
            return $"Файл «{path}» порожній або не знайдений.";

        var sb = new StringBuilder();
        int ok = 0;

        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

            var parts = line.Split(';');
            if (parts.Length < 4
                || !int.TryParse(parts[2].Trim(), out var prio)
                || !Enum.TryParse<Specialty>(parts[3].Trim(), true, out var spec))
            {
                _log.Warn(Src, $"Пропущено некоректний рядок при імпорті: {line}");
                sb.AppendLine($"• Пропущено: {line}");
                continue;
            }

            try
            {
                var res = Admit(parts[0].Trim(), parts[1].Trim(), prio, spec);
                ok++;
                sb.AppendLine("• " + res.Replace("\n", " "));
            }
            catch (Exception ex)
            {
                _log.Warn(Src, $"Помилка імпорту «{parts[0].Trim()}»: {ex.Message}");
                sb.AppendLine($"• Помилка ({parts[0].Trim()}): {ex.Message}");
            }
        }

        return $"Імпортовано пацієнтів із «{path}»: {ok}\n" + sb.ToString().TrimEnd();
    }

    public string BuildReport()
    {
        lock (Sync)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Звіт ===");
            sb.AppendLine($"Лікарня: {Name} ({DateTime.Now:yyyy-MM-dd HH:mm})");
            sb.AppendLine($"Лікарі ({_doctors.Count}):");
            foreach (var d in _doctors) sb.AppendLine("  " + d.Describe());
            sb.AppendLine("Палати:");
            foreach (var w in _wards) sb.AppendLine("  " + w.Describe());
            sb.AppendLine($"Черга ({_queue.Count}):");
            foreach (var p in _queue) sb.AppendLine("  " + p.Describe());
            sb.AppendLine($"Виписано та призначення ({_discharged.Count}):");
            foreach (var item in _discharged) sb.AppendLine("  " + item);
            sb.AppendLine($"Аптека ({_pharmacy.Items.Count} позицій):");
            foreach (var m in _pharmacy.Items) sb.AppendLine("  " + m.Describe());
            return sb.ToString();
        }
    }

    private static WardType RequiredType(Patient p) => p.IsCritical() ? WardType.Intensive : WardType.General;

    private static string GetDefaultPrescription(Specialty specialty) => specialty switch
    {
        Specialty.Therapist => "Парацетамол 500 мг, Вітамін C",
        Specialty.Surgeon => "Ібупрофен 400 мг, антисептична обробка",
        Specialty.Pediatrician => "Нурофен дитячий, тепле пиття",
        Specialty.Cardiologist => "Кардіомагніл 75 мг, контроль тиску",
        Specialty.Neurologist => "Магній B6, режим спокою",
        _ => "Загальнозміцнююча терапія"
    };

    private void RecordHistory(string text)
    {
        _history.Insert(0, $"[{DateTime.Now:dd.MM.yyyy HH:mm:ss}] {text}");
        if (_history.Count > 100)
            _history.RemoveAt(_history.Count - 1);
    }

    private void SaveState()
    {
        if (!_persistToFile) return;
        try
        {
            var dto = new HospitalSnapshot
            {
                NextId = _nextId,
                Doctors = _doctors.Select(d => new DoctorDto(d.Name, d.Specialty, d.Experience, d.Room)).ToList(),
                Wards = _wards.Select(w => new WardDto(w.Number, w.Type, w.Capacity,
                    w.Patients.Select(p => new PatientDto(p.Id, p.Name, p.Diagnosis, p.Priority, p.Specialty)).ToList())).ToList(),
                Queue = _queue.Select(p => new PatientDto(p.Id, p.Name, p.Diagnosis, p.Priority, p.Specialty)).ToList(),
                Discharged = _discharged.ToList(),
                History = _history.ToList(),
                Pharmacy = _pharmacy.Items.Select(m => new MedicationDto(m.Name, m.Price, m.Stock)).ToList()
            };
            var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(StateFile, json, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            _log.Error(Src, "Не вдалося зберегти стан лікарні у файл.", ex);
        }
    }

    private bool LoadState()
    {
        try
        {
            if (!File.Exists(StateFile)) return false;
            var json = File.ReadAllText(StateFile, Encoding.UTF8);
            var dto = JsonSerializer.Deserialize<HospitalSnapshot>(json);
            if (dto == null || dto.Wards.Count == 0 || dto.Doctors.Count == 0) return false;

            _nextId = dto.NextId;
            _doctors.Clear();
            foreach (var d in dto.Doctors)
            {
                Doctor doc = d.Specialty switch
                {
                    Specialty.Therapist => new Therapist(d.Name, d.Experience, d.Room),
                    Specialty.Surgeon => new Surgeon(d.Name, d.Experience, d.Room),
                    Specialty.Pediatrician => new Pediatrician(d.Name, d.Experience, d.Room),
                    Specialty.Cardiologist => new Cardiologist(d.Name, d.Experience, d.Room),
                    Specialty.Neurologist => new Neurologist(d.Name, d.Experience, d.Room),
                    _ => new Therapist(d.Name, d.Experience, d.Room)
                };
                _doctors.Add(doc);
            }

            _wards.Clear();
            foreach (var w in dto.Wards)
            {
                var ward = new Ward(w.Number, w.Type, w.Capacity);
                foreach (var p in w.Patients)
                    ward.TryAdmit(new Patient(p.Id, p.Name, p.Diagnosis, p.Priority, p.Specialty));
                _wards.Add(ward);
            }

            _queue.Clear();
            foreach (var p in dto.Queue)
                _queue.Add(new Patient(p.Id, p.Name, p.Diagnosis, p.Priority, p.Specialty));

            _discharged.Clear();
            _discharged.AddRange(dto.Discharged);

            _history.Clear();
            _history.AddRange(dto.History);

            if (dto.Pharmacy.Count > 0)
                _pharmacy.ReplaceAll(dto.Pharmacy.Select(m => new Medication(m.Name, m.Price, m.Stock)));

            _log.Info(Src, $"Відновлено збережений стан лікарні з «{StateFile}» (записів історії: {_history.Count}).");
            return true;
        }
        catch (Exception ex)
        {
            _log.Error(Src, "Помилка відновлення збереженого стану лікарні.", ex);
            return false;
        }
    }

    private sealed class HospitalSnapshot
    {
        public int NextId { get; set; } = 1;
        public List<DoctorDto> Doctors { get; set; } = new();
        public List<WardDto> Wards { get; set; } = new();
        public List<PatientDto> Queue { get; set; } = new();
        public List<string> Discharged { get; set; } = new();
        public List<string> History { get; set; } = new();
        public List<MedicationDto> Pharmacy { get; set; } = new();
    }

    private sealed record DoctorDto(string Name, Specialty Specialty, int Experience, string Room);
    private sealed record PatientDto(int Id, string Name, string Diagnosis, int Priority, Specialty Specialty);
    private sealed record WardDto(int Number, WardType Type, int Capacity, List<PatientDto> Patients);
    private sealed record MedicationDto(string Name, decimal Price, int Stock);
}
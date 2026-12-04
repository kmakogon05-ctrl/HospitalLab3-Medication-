using System.Text;

namespace HospitalApp;

public class Hospital : IHospital // головний сервіс лікарні, реалізація інтерфейсу IHospital
{
    private const string Src = nameof(Hospital);
    private readonly IAppLogger _log; // перевіряє наявність хоча б одного лікаря та однієї палати й логує створення лікарні(log, doctors, wards)
    private readonly List<Doctor> _doctors; 
    private readonly List<Ward> _wards; 
    private readonly List<Patient> _queue = new(); 
    private readonly List<string> _discharged = new(); //для звіту
    private int _nextId = 1;

    public object Sync { get; } = new(); 
    public string Name => "Міська лікарня";
    public IReadOnlyList<Doctor> Doctors => _doctors; //інкапсуляція:інші класи бачать список, але не можуть викликати
    public IReadOnlyList<Ward> Wards => _wards;
    public IReadOnlyList<Patient> Queue => _queue;
    public IReadOnlyList<string> Discharged => _discharged;

    // Залежності приходять через конструктор (Dependency Injection)
    public Hospital(IAppLogger log, IEnumerable<Doctor> doctors, IEnumerable<Ward> wards)
    {
        _log = log ?? throw new ArgumentNullException(nameof(log));
        _doctors = (doctors ?? throw new ArgumentNullException(nameof(doctors))).ToList();
        _wards = (wards ?? throw new ArgumentNullException(nameof(wards))).ToList();
        if (_doctors.Count == 0 || _wards.Count == 0)
            throw new ArgumentException("Лікарні потрібен хоча б один лікар і одна палата.");
        _log.Info(Src, $"Лікарню створено: лікарів {_doctors.Count}, палат {_wards.Count}.");
    }

    public string HireDoctor(string name, Specialty specialty, int experience = 1, string room = "101") //приймає на роботу лікаря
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
            return $"На роботу прийнято лікаря: {doctor.Describe()}.";
        }
    }

    public string Admit(string name, string diagnosis, int priority, Specialty specialty) //розподіл за пріоритетом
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
                _discharged.Add(patient.Name);
                _log.Info(Src, $"Амбулаторний прийом завершено для {patient.Name}.");
                return $"{exam}\nПалата не потрібна: пацієнта відправлено додому.";
            }

            var ward = _wards.FirstOrDefault(w => w.Type == RequiredType(patient) && !w.IsFull);
            if (ward != null && ward.TryAdmit(patient))
            {
                _log.Info(Src, $"Пацієнта {patient.Name} розміщено в палаті №{ward.Number}.");
                return $"{exam}\nПокладено в палату №{ward.Number} ({ward.TypeName}).";
            }

            _queue.Add(patient);
            _queue.Sort((a, b) => a.Priority != b.Priority ? a.Priority.CompareTo(b.Priority) : a.Id.CompareTo(b.Id));
            var position = _queue.IndexOf(patient) + 1;
            _log.Warn(Src, $"Вільних місць немає: {patient.Name} у черзі, позиція {position}.");
            return $"{exam}\nВільних місць немає: пацієнта поставлено в чергу, позиція {position}.";
        }
    }

    public string Discharge(string name, string? medications = null) //виписка пацієнта з палати, призначення ліків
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

                var doctor = _doctors.FirstOrDefault(d => d.Specialty == patient.Specialty) ?? _doctors.First(); //знаходить лікаря потрібної спеціальності
                var prescribed = string.IsNullOrWhiteSpace(medications)
                    ? GetDefaultPrescription(patient.Specialty)
                    : medications.Trim();

                var record = $"{patient.Name} (лікар {doctor.Name} призначив: {prescribed})";
                _discharged.Add(record);

                _log.Info(Src, $"Виписано пацієнта {patient.Name} із палати №{ward.Number}. Лікар {doctor.Name} призначив: {prescribed}.");
                var message = $"Виписано {patient.Name} із палати №{ward.Number}.\nЛікар {doctor.Name} призначив ліки: {prescribed}.";

                var next = _queue.FirstOrDefault(p => RequiredType(p) == ward.Type);
                if (next != null && ward.TryAdmit(next))
                {
                    _queue.Remove(next);
                    _log.Info(Src, $"Пацієнта {next.Name} переведено з черги в палату №{ward.Number}.");
                    message += $"\nНа його місце з черги переведено: {next.Name}.";
                }
                return message;
            }

            _log.Warn(Src, $"Пацієнта {name} не знайдено.");
            throw new KeyNotFoundException($"Пацієнта «{name}» не знайдено в палатах.");
        }
    }

    public string BuildReport() //звіт про стан лікарні: палати, черга, лікарі, виписані
    {
        lock (Sync)
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Звіт ===");
            sb.AppendLine("Палати:");
            foreach (var w in _wards) sb.AppendLine("  " + w.Describe());
            sb.AppendLine($"Черга очікування ({_queue.Count}):");
            for (int i = 0; i < _queue.Count; i++) sb.AppendLine($"  {i + 1}. {_queue[i].Describe()}");
            sb.AppendLine("Лікарі:");
            foreach (var d in _doctors) sb.AppendLine("  " + d.Describe());
            sb.AppendLine("Виписано: " + (_discharged.Count == 0 ? "—" : string.Join(", ", _discharged)));
            return sb.ToString();
        }
    }

    private static string GetDefaultPrescription(Specialty specialty) => specialty switch //призначення ліків за спеціальністю
    {
        Specialty.Therapist => "Парацетамол 500 мг, Вітамін C",
        Specialty.Surgeon => "Ібупрофен 400 мг, обробка швів Хлоргексидином",
        Specialty.Pediatrician => "Нурофен дитячий, тепле пиття",
        Specialty.Cardiologist => "Кардіомагніл 75 мг, контроль тиску",
        Specialty.Neurologist => "Магній B6, Гліцин",
        _ => "Загальнозміцнювальні вітаміни"
    };

    private static WardType RequiredType(Patient p) => p.IsCritical() ? WardType.Intensive : WardType.General;
}
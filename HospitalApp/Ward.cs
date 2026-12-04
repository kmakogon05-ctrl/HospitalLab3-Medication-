namespace HospitalApp;

public class Ward //керує місцями у палаті
{
    private readonly List<Patient> _patients = new();

    public int Number { get; }
    public WardType Type { get; }
    public int Capacity { get; }
    public IReadOnlyList<Patient> Patients => _patients;
    public int FreeBeds => Capacity - _patients.Count;
    public bool IsFull => FreeBeds <= 0;
    public string TypeName => Type == WardType.Intensive ? "реанімація" : "звичайна";

    public Ward(int number, WardType type, int capacity)
    {
        if (capacity <= 0) throw new ArgumentException("Місткість палати має бути більшою за 0.");
        Number = number;
        Type = type;
        Capacity = capacity;
    }

    public bool TryAdmit(Patient patient) //додає пацієнта якщо є вільне місце, повертає true якщо додано, false якщо немає місця
    {
        if (patient == null) throw new ArgumentNullException(nameof(patient));
        if (IsFull) return false;
        _patients.Add(patient);
        patient.WardNumber = Number;
        return true;
    }

    public Patient? Discharge(string name) // видаляє пацієнта за іменем, повертає пацієнта якщо знайдено, null якщо не знайдено
    {
        var patient = _patients.FirstOrDefault(p => string.Equals(p.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (patient == null) return null;
        _patients.Remove(patient);
        patient.WardNumber = null;
        return patient;
    }

    public string Describe() //вивід
    {
        var names = _patients.Count == 0
            ? "вільна"
            : string.Join(", ", _patients.Select(p => $"{p.Name} ({p.Diagnosis}, пріоритет {p.Priority})"));
        return $"Палата {Number} [{TypeName}] {_patients.Count}/{Capacity}: {names}";
    }
}

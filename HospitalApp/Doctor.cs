namespace HospitalApp;

/// <summary>Абстрактний лікар: спільні дані, а Examine кожен тип реалізує по-своєму.</summary>
public abstract class Doctor
{
    public string Name { get; }
    public int Experience { get; } // інкапсуляція: змінюється тільки через конструктор
    public string Room { get; }
    public int PatientsTreated { get; private set; }   // інкапсуляція: змінюється тільки через RegisterVisit
    public abstract Specialty Specialty { get; }

    protected Doctor(string name, int experience, string room)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я лікаря не може бути порожнім.");
        if (experience < 0)
            throw new ArgumentException("Стаж не може бути від'ємним.");
        Name = name;
        Experience = experience;
        Room = room;
    }

    public abstract string Examine(Patient patient); //поліморфізм, абстрактний метод

    public void RegisterVisit() => PatientsTreated++; //збільшує лічильник прийнятих пацієнтів;

    public virtual string Describe() =>
        $"Лікар ({(Specialty == Specialty.Surgeon ? "хірург" : "терапевт")}) {Name}, стаж {Experience} р., кабінет {Room}, прийнято пацієнтів: {PatientsTreated}";

    protected static void Check(Patient? patient) //
    {
        if (patient == null) throw new ArgumentNullException(nameof(patient));
    }
} 

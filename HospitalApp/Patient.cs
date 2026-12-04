namespace HospitalApp;

public class Patient
{
    public int Id { get; }
    public string Name { get; }
    public string Diagnosis { get; }
    public int Priority { get; }              // 1 — критичний ... 4 — легкий
    public Specialty Specialty { get; }
    public int? WardNumber { get; internal set; }   // змінює лише Ward

    public Patient(int id, string name, string diagnosis, int priority, Specialty specialty) 
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ім'я пацієнта не може бути порожнім.");
        if (string.IsNullOrWhiteSpace(diagnosis))
            throw new ArgumentException("Діагноз не може бути порожнім.");
        if (priority < 1 || priority > 4)
            throw new ArgumentException("Пріоритет має бути від 1 до 4.");

        Id = id;
        Name = name.Trim();
        Diagnosis = diagnosis.Trim();
        Priority = priority;
        Specialty = specialty;
    }

    public bool IsCritical() => Priority == 1; // повертає true при пріоритеті 1

    public bool NeedsWard() => Priority <= 2; // повертає true при пріоритеті 1 або 2

    public string Describe() => //формує опис пацієнта для логування
        $"{Name}: {Diagnosis} (пріоритет {Priority}, {(Specialty == Specialty.Surgeon ? "хірург" : "терапевт")})";
}

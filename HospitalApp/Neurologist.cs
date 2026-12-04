namespace HospitalApp;

public class Neurologist : Doctor
{
    public override Specialty Specialty => Specialty.Neurologist;

    public Neurologist(string name, int experience, string room)
        : base(name, experience, room) { }

    public override string Examine(Patient patient)
        => $"Невролог {Name} провів неврологічний огляд пацієнта {patient.Name} ({patient.Diagnosis}).";
}
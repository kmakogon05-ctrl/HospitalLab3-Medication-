namespace HospitalApp;

public class Therapist : Doctor
{
    public int Prescriptions { get; private set; }
    public override Specialty Specialty => Specialty.Therapist; //поліморфізм, перевизначення властивості

    public Therapist(string name, int experience, string room) : base(name, experience, room) { }

    public override string Examine(Patient patient) //поліморфізм, перевизначення методу
    {
        Check(patient);
        Prescriptions++;
        return $"[Терапевт {Name}] проводить огляд і призначає лікування: {patient.Name} ({patient.Diagnosis})";
    }

    public override string Describe() => base.Describe() + $", призначень: {Prescriptions}"; //поліморфізм(це коли одна й та сама команда дає різний результат)
}

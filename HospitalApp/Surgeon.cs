namespace HospitalApp;

public class Surgeon : Doctor
{
    public int UrgentOperations { get; private set; }
    public override Specialty Specialty => Specialty.Surgeon; // поліморфізм

    public Surgeon(string name, int experience, string room) : base(name, experience, room) { }

    public override string Examine(Patient patient) //поліморфізм
    {
        Check(patient);
        var text = $"[Хірург {Name}] оглядає і готує до втручання: {patient.Name} ({patient.Diagnosis})";
        if (patient.IsCritical())
        {
            UrgentOperations++;
            text += "\n  Терміново готується операція!";
        }
        return text;
    }

    public override string Describe() => base.Describe() + $", термінових операцій: {UrgentOperations}"; // поліморфізм
}

namespace HospitalApp;

public class Cardiologist : Doctor
{
    public override Specialty Specialty => Specialty.Cardiologist;

    public Cardiologist(string name, int experience, string room)
        : base(name, experience, room) { }

    public override string Examine(Patient patient) //поліморфізм, реалізація для кардіолога
        => $"Кардіолог {Name} перевірив серце та ЕКГ пацієнта {patient.Name} ({patient.Diagnosis}).";
}
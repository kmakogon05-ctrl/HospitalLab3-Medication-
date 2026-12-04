namespace HospitalApp;

public class Pediatrician : Doctor
{
    public override Specialty Specialty => global::HospitalApp.Specialty.Pediatrician; //поліморфізм, перевизначення властивості

    public Pediatrician(string name, int experience, string room) // конструктор, виклик базового конструктора
        : base(name, experience, room) { }

    public override string Examine(Patient patient) //специфічний медичний висновкок для кожного фаху
        => $"Педіатр {Name} оглянув пацієнта {patient.Name} ({patient.Diagnosis}).";
}
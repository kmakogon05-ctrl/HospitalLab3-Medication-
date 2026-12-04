using HospitalApp;

namespace HospitalApp.Tests;

public class ModelTests // перевіряє, що моделі Hospital, Ward, Patient та Doctor працюють правильно
{
    [Theory] //для параметризованих перевірок
    [InlineData("", "Грип", 3)] // перевіряє, що конструктор викидає виняток, якщо ім'я порожнє
    [InlineData("Олег", "", 3)] // перевіряє, що конструктор викидає виняток, якщо діагноз порожній
    [InlineData("Олег", "Грип", 0)] // перевіряє, що конструктор викидає виняток, якщо пріоритет недопустимий
    [InlineData("Олег", "Грип", 5)] // перевіряє, що конструктор викидає виняток, якщо пріоритет недопустимий
    public void Patient_InvalidData_Throws(string name, string diagnosis, int priority)
    {
        Assert.Throws<ArgumentException>(() => new Patient(1, name, diagnosis, priority, Specialty.Therapist));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Patient_Priority1_IsCriticalAndNeedsWard()
    {
        var p = new Patient(1, "Андрій", "Апендицит", 1, Specialty.Surgeon);
        Assert.True(p.IsCritical());
        Assert.True(p.NeedsWard());
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Patient_Priority4_DoesNotNeedWard()
    {
        var p = new Patient(1, "Тарас", "Грип", 4, Specialty.Therapist);
        Assert.False(p.NeedsWard());
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Ward_TryAdmit_FillsAndRejectsWhenFull()
    {
        var ward = new Ward(1, WardType.General, 1);
        var a = new Patient(1, "Олег", "Пневмонія", 2, Specialty.Therapist);
        var b = new Patient(2, "Ірина", "Перелом", 2, Specialty.Surgeon);

        Assert.True(ward.TryAdmit(a));
        Assert.Equal(1, a.WardNumber);
        Assert.False(ward.TryAdmit(b));
        Assert.True(ward.IsFull);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Ward_Discharge_ReturnsPatientAndFreesBed()
    {
        var ward = new Ward(1, WardType.General, 2);
        ward.TryAdmit(new Patient(1, "Олег", "Пневмонія", 2, Specialty.Therapist));

        var discharged = ward.Discharge("олег");

        Assert.NotNull(discharged);
        Assert.Null(discharged!.WardNumber);
        Assert.Equal(2, ward.FreeBeds);
        Assert.Null(ward.Discharge("Невідомий"));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Ward_InvalidCapacity_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Ward(1, WardType.General, 0));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Surgeon_CriticalPatient_CountsUrgentOperation()
    {
        var surgeon = new Surgeon("Коваль", 10, "201");
        var text = surgeon.Examine(new Patient(1, "Андрій", "Апендицит", 1, Specialty.Surgeon));

        Assert.Contains("Терміново", text);
        Assert.Equal(1, surgeon.UrgentOperations);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Doctors_Polymorphism_DifferentExamineText()
    {
        Doctor therapist = new Therapist("Петренко", 5, "101");
        Doctor surgeon = new Surgeon("Коваль", 5, "201");
        var patient = new Patient(1, "Олег", "Пневмонія", 2, Specialty.Therapist);

        Assert.NotEqual(therapist.Examine(patient), surgeon.Examine(patient));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Doctor_RegisterVisit_IncrementsCounter()
    {
        var doctor = new Therapist("Петренко", 5, "101");
        doctor.RegisterVisit();
        doctor.RegisterVisit();
        Assert.Equal(2, doctor.PatientsTreated);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Doctor_NegativeExperience_Throws()
    {
        Assert.Throws<ArgumentException>(() => new Surgeon("Коваль", -1, "201"));
    }
}

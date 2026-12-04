using HospitalApp;

namespace HospitalApp.Tests;

public class HospitalTests // перевіряє, що модель Hospital працює правильно
{
    // 1 реанімація (1 місце) + 1 звичайна палата (1 місце), по одному лікарю
    private static (Hospital hospital, FakeLogger log) Create()
    {
        var log = new FakeLogger();
        var hospital = new Hospital(log,
            new Doctor[] { new Therapist("Петренко", 5, "101"), new Surgeon("Коваль", 8, "201") },
            new[] { new Ward(1, WardType.Intensive, 1), new Ward(2, WardType.General, 1) });
        return (hospital, log);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає лікарів
    public void Constructor_NoDoctors_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            new Hospital(new FakeLogger(), Array.Empty<Doctor>(), new[] { new Ward(1, WardType.General, 1) }));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_CriticalPatient_GoesToIntensiveWard()
    {
        var (hospital, _) = Create();
        hospital.Admit("Андрій", "Апендицит", 1, Specialty.Surgeon);

        Assert.Single(hospital.Wards[0].Patients);
        Assert.Empty(hospital.Wards[1].Patients);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_NormalPatient_GoesToGeneralWard()
    {
        var (hospital, _) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);

        Assert.Single(hospital.Wards[1].Patients);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_MildPatient_SentHomeWithoutWard()
    {
        var (hospital, _) = Create();
        var text = hospital.Admit("Тарас", "Грип", 4, Specialty.Therapist);

        Assert.Contains("додому", text);
        Assert.Contains("Тарас", hospital.Discharged);
        Assert.All(hospital.Wards, w => Assert.Empty(w.Patients));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_NoFreeBeds_PutsPatientInQueue()
    {
        var (hospital, log) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);
        hospital.Admit("Катерина", "Пневмонія", 2, Specialty.Therapist);

        Assert.Single(hospital.Queue);
        Assert.Contains(log.Lines, l => l.StartsWith("WARN") && l.Contains("Катерина"));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Queue_IsSortedByPriority()
    {
        var (hospital, _) = Create();
        hospital.Admit("Андрій", "Апендицит", 1, Specialty.Surgeon);   // займає реанімацію
        hospital.Admit("Ірина", "Перелом", 2, Specialty.Surgeon);       // займає звичайну
        hospital.Admit("Марія", "Перелом", 2, Specialty.Surgeon);       // черга
        hospital.Admit("Богдан", "Апендицит", 1, Specialty.Surgeon);    // черга, але важливіший

        Assert.Equal("Богдан", hospital.Queue[0].Name);
        Assert.Equal("Марія", hospital.Queue[1].Name);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Discharge_PromotesPatientFromQueue()
    {
        var (hospital, _) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);
        hospital.Admit("Катерина", "Пневмонія", 2, Specialty.Therapist);

        var text = hospital.Discharge("Олег");

        Assert.Empty(hospital.Queue);
        Assert.Equal("Катерина", hospital.Wards[1].Patients[0].Name);
        Assert.Contains("Катерина", text);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Discharge_PatientInQueue_DoesNotThrowAndKeepsQueue()
    {
        var (hospital, _) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);
        hospital.Admit("Катерина", "Пневмонія", 2, Specialty.Therapist);

        var text = hospital.Discharge("Катерина");

        Assert.Contains("черзі", text);
        Assert.Single(hospital.Queue);
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Discharge_Unknown_ThrowsKeyNotFound()
    {
        var (hospital, _) = Create();
        Assert.Throws<KeyNotFoundException>(() => hospital.Discharge("Ніхто"));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Discharge_EmptyName_ThrowsArgumentException()
    {
        var (hospital, _) = Create();
        Assert.Throws<ArgumentException>(() => hospital.Discharge("  "));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_InvalidPriority_ThrowsArgumentException()
    {
        var (hospital, _) = Create();
        Assert.Throws<ArgumentException>(() => hospital.Admit("Олег", "Грип", 9, Specialty.Therapist));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void Admit_WritesToLog()
    {
        var (hospital, log) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);

        Assert.Contains(log.Lines, l => l.StartsWith("INFO") && l.Contains("Зареєстровано пацієнта"));
    }

    [Fact] // перевіряє, що конструктор викидає виняток, якщо немає палат
    public void BuildReport_ContainsWardsQueueAndDoctors()
    {
        var (hospital, _) = Create();
        hospital.Admit("Олег", "Пневмонія", 2, Specialty.Therapist);

        var report = hospital.BuildReport();

        Assert.Contains("=== Звіт ===", report);
        Assert.Contains("Палата 2", report);
        Assert.Contains("Петренко", report);
    }
}

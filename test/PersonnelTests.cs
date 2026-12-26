using NUnit.Framework;
using Staff;

public class PersonnelTests
{
    [Test]
    public void DepartmentTotals() //проверяет количество сотрудников, сумму и средний оклад по отделам
    {
        using var db = new StaffStore(":memory:");
        var service = new Personnel(db);
        var rows = service.Report(1);
        Assert.That(rows.Count, Is.EqualTo(2));
        Assert.That(rows[0], Is.EqualTo(new Summary("Разработка", 2, 130000, 65000)));
        Assert.That(rows[1].Count, Is.Zero);
        Assert.That(rows[1].Average, Is.Zero);
        Assert.That(service.Report(2)[0].Total, Is.EqualTo(50000));
    }

    [Test]
    public void ChangesSurviveRestart() //проверяет сохранение данных после повторного открытия базы, редактирование и удаление сотрудника
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".db");
        try
        {
            using (var db = new StaffStore(path))
                new Personnel(db).Save(new Employee(0, 2, " Сергей ", "Инженер", 42000));
            using var reopened = new StaffStore(path);
            var service = new Personnel(reopened);
            var person = reopened.Employees().Single(p => p.Name == "Сергей");
            service.Save(person with { Salary = 48000 });
            Assert.That(service.Report(1)[1].Total, Is.EqualTo(48000));
            reopened.Delete(person.Id);
            Assert.That(service.Report(1)[1].Count, Is.Zero);
        }
        finally { File.Delete(path); }
    }

    [TestCase("", 100)]
    [TestCase("Иван", 0)]
    [TestCase("Иван", -1)]
    public void InvalidCard(string name, int salary) //проверяет, что нельзя сохранить сотрудника с пустым именем, нулевым или отрицательным окладом
    {
        using var db = new StaffStore(":memory:");
        var service = new Personnel(db);
        Assert.Throws<ArgumentException>(() => service.Save(new Employee(0, 1, name, "Инженер", salary)));
        Assert.That(db.Employees().Count, Is.EqualTo(3));
    }

    [Test]
    public void NotificationAndOrder() //проверяет сортировку отделов по сумме окладов и вызов событий при добавлении и удалении сотрудника
    {
        using var db = new StaffStore(":memory:");
        var service = new Personnel(db);
        int notifications = 0;
        service.Changed += () => notifications++;
        service.Save(new Employee(0, 2, "Олег", "Мастер", 140000));
        Assert.That(service.Report(1)[0].Department, Is.EqualTo("Разработка"));
        service.Order = new ByTotal();
        Assert.That(service.Report(1)[0].Department, Is.EqualTo("Поддержка"));
        service.Delete(db.Employees().Single(e => e.DepartmentId == 2).Id);
        Assert.That(notifications, Is.EqualTo(2));
    }
}

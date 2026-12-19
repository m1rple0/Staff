namespace Staff;

public record Division(long Id, string Name);
public record Department(long Id, long DivisionId, string Name);
public record Employee(long Id, long DepartmentId, string Name, string Job, int Salary);
public record Summary(string Department, int Count, long Total, decimal Average);

public interface IStaffStore
{
    List<Division> Divisions();
    List<Department> Departments();
    List<Employee> Employees();
    void Save(Employee employee);
    void Delete(long id);
}

public class Personnel
{
    private readonly IStaffStore store;
    public event Action Changed;
    public IReportOrder Order { get; set; } = new ByCode();

    public void Delete(long id)
    {
        store.Delete(id);
        Changed?.Invoke();
    }

    public Personnel(IStaffStore store)
    {
        this.store = store;
    }

    public void Save(Employee person)
    {
        if (string.IsNullOrWhiteSpace(person.Name) || string.IsNullOrWhiteSpace(person.Job))
            throw new ArgumentException("Укажите ФИО и должность.");
        if (person.Salary <= 0)
            throw new ArgumentException("Оклад должен быть положительным.");
        store.Save(person with { Name = person.Name.Trim(), Job = person.Job.Trim() });
        Changed?.Invoke();
    }

    public List<Summary> Report(long divisionId)
    {
        var result = new List<Summary>();
        var people = store.Employees();
        foreach (var department in store.Departments())
        {
            if (department.DivisionId != divisionId)
                continue;

            var group = people.Where(p => p.DepartmentId == department.Id).ToList();
            long total = group.Sum(p => (long)p.Salary);
            decimal mean = group.Count == 0 ? 0 : (decimal)total / group.Count;
            result.Add(new Summary(department.Name, group.Count, total, Math.Round(mean, 2)));
        }
        return Order.Sort(result).ToList();
    }
}


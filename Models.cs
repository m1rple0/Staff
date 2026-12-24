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

        Employee card = person with
        {
            Name = person.Name.Trim(),
            Job = person.Job.Trim()
        };

        store.Save(card);
        Changed?.Invoke();
    }

    public List<Summary> Report(long divisionId)
    {
        List<Summary> result = new List<Summary>();
        List<Employee> people = store.Employees();

        foreach (Department department in store.Departments())
        {
            if (department.DivisionId != divisionId)
                continue;

            Summary row = CalculateSummary(department, people);
            result.Add(row);
        }

        return Order.Sort(result).ToList();
    }

    private Summary CalculateSummary(Department department, List<Employee> people)
    {
        int count = 0;
        long total = 0;

        foreach (Employee person in people)
        {
            if (person.DepartmentId == department.Id)
            {
                count++;
                total += person.Salary;
            }
        }

        decimal average = 0;
        if (count > 0)
        {
            average = (decimal)total / count;
            average = Math.Round(average, 2);
        }

        return new Summary(department.Name, count, total, average);
    }
}

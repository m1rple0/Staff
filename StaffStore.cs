using System.Data.SQLite;

namespace Staff;

public class StaffStore : IStaffStore, IDisposable
{
    private readonly SQLiteConnection db;

    public StaffStore(string file)
    {
        db = new SQLiteConnection(new SQLiteConnectionStringBuilder { DataSource = file }.ToString());
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            PRAGMA foreign_keys=ON;
            BEGIN;
            CREATE TABLE IF NOT EXISTS Division(Id INTEGER PRIMARY KEY, Name TEXT UNIQUE NOT NULL);
            CREATE TABLE IF NOT EXISTS Department(Id INTEGER PRIMARY KEY,
                DivisionId INTEGER NOT NULL REFERENCES Division(Id), Name TEXT NOT NULL,
                UNIQUE(DivisionId, Name));
            CREATE TABLE IF NOT EXISTS Employee(Id INTEGER PRIMARY KEY,
                DepartmentId INTEGER NOT NULL REFERENCES Department(Id),
                Name TEXT NOT NULL, Job TEXT NOT NULL, Salary INTEGER NOT NULL CHECK(Salary>0));
            CREATE TABLE IF NOT EXISTS SeedFlag(Id INTEGER PRIMARY KEY);
            CREATE INDEX IF NOT EXISTS ByDepartment ON Employee(DepartmentId);
            INSERT OR IGNORE INTO Division VALUES (1,'Техническое'),(2,'Коммерческое');
            INSERT OR IGNORE INTO Department VALUES
                (1,1,'Разработка'),(2,1,'Поддержка'),(3,2,'Продажи'),(4,2,'Закупки');
            INSERT INTO Employee(DepartmentId,Name,Job,Salary)
                SELECT 1,'Иван Петров','Программист',70000 WHERE NOT EXISTS(SELECT 1 FROM SeedFlag);
            INSERT INTO Employee(DepartmentId,Name,Job,Salary)
                SELECT 1,'Анна Волкова','Аналитик',60000 WHERE NOT EXISTS(SELECT 1 FROM SeedFlag);
            INSERT INTO Employee(DepartmentId,Name,Job,Salary)
                SELECT 3,'Олег Орлов','Менеджер',50000 WHERE NOT EXISTS(SELECT 1 FROM SeedFlag);
            INSERT OR IGNORE INTO SeedFlag VALUES(1);
            COMMIT;
            """;
        command.ExecuteNonQuery();
    }

    private List<T> Read<T>(string sql, Func<SQLiteDataReader, T> convert)
    {
        using var command = new SQLiteCommand(sql, db);
        using var rows = command.ExecuteReader();
        var result = new List<T>();
        while (rows.Read())
            result.Add(convert(rows));
        return result;
    }

    public List<Division> Divisions() =>
        Read("SELECT Id,Name FROM Division ORDER BY Id", r => new Division(r.GetInt64(0), r.GetString(1)));

    public List<Department> Departments() =>
        Read("SELECT Id,DivisionId,Name FROM Department ORDER BY Id",
             r => new Department(r.GetInt64(0), r.GetInt64(1), r.GetString(2)));

    public List<Employee> Employees() =>
        Read("SELECT Id,DepartmentId,Name,Job,Salary FROM Employee ORDER BY Name",
             r => new Employee(r.GetInt64(0), r.GetInt64(1), r.GetString(2), r.GetString(3), r.GetInt32(4)));

    public void Save(Employee person)
    {
        using var command = db.CreateCommand();
        command.CommandText = person.Id == 0
            ? "INSERT INTO Employee(DepartmentId,Name,Job,Salary) VALUES(@dep,@name,@job,@salary)"
            : "UPDATE Employee SET DepartmentId=@dep,Name=@name,Job=@job,Salary=@salary WHERE Id=@id";
        command.Parameters.AddWithValue("@id", person.Id);
        command.Parameters.AddWithValue("@dep", person.DepartmentId);
        command.Parameters.AddWithValue("@name", person.Name);
        command.Parameters.AddWithValue("@job", person.Job);
        command.Parameters.AddWithValue("@salary", person.Salary);
        command.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using var command = new SQLiteCommand("DELETE FROM Employee WHERE Id=@id", db);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public void Dispose() => db.Dispose();
}

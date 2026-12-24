using System.Data.SQLite;

namespace Staff;

public class StaffStore : IStaffStore, IDisposable
{
    private readonly SQLiteConnection db;

    public StaffStore(string file)
    {
        SQLiteConnectionStringBuilder settings = new SQLiteConnectionStringBuilder();
        settings.DataSource = file;

        db = new SQLiteConnection(settings.ToString());
        db.Open();
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using SQLiteCommand command = db.CreateCommand();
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

    public List<Division> Divisions()
    {
        string sql = "SELECT Id, Name FROM Division ORDER BY Id";
        using SQLiteCommand command = new SQLiteCommand(sql, db);
        using SQLiteDataReader rows = command.ExecuteReader();
        List<Division> result = new List<Division>();

        while (rows.Read())
        {
            long id = rows.GetInt64(0);
            string name = rows.GetString(1);

            result.Add(new Division(id, name));
        }

        return result;
    }

    public List<Department> Departments()
    {
        string sql = "SELECT Id, DivisionId, Name FROM Department ORDER BY Id";
        using SQLiteCommand command = new SQLiteCommand(sql, db);
        using SQLiteDataReader rows = command.ExecuteReader();
        List<Department> result = new List<Department>();

        while (rows.Read())
        {
            long id = rows.GetInt64(0);
            long divisionId = rows.GetInt64(1);
            string name = rows.GetString(2);

            result.Add(new Department(id, divisionId, name));
        }

        return result;
    }

    public List<Employee> Employees()
    {
        string sql = "SELECT Id, DepartmentId, Name, Job, Salary FROM Employee ORDER BY Name";
        using SQLiteCommand command = new SQLiteCommand(sql, db);
        using SQLiteDataReader rows = command.ExecuteReader();
        List<Employee> result = new List<Employee>();

        while (rows.Read())
        {
            long id = rows.GetInt64(0);
            long departmentId = rows.GetInt64(1);
            string name = rows.GetString(2);
            string job = rows.GetString(3);
            int salary = rows.GetInt32(4);

            result.Add(new Employee(id, departmentId, name, job, salary));
        }

        return result;
    }

    public void Save(Employee person)
    {
        using SQLiteCommand command = db.CreateCommand();
        if (person.Id == 0)
        {
            command.CommandText = """
                INSERT INTO Employee(DepartmentId, Name, Job, Salary)
                VALUES(@dep, @name, @job, @salary)
                """;
        }
        else
        {
            command.CommandText = """
                UPDATE Employee
                SET DepartmentId = @dep, Name = @name, Job = @job, Salary = @salary
                WHERE Id = @id
                """;
            command.Parameters.AddWithValue("@id", person.Id);
        }

        command.Parameters.AddWithValue("@dep", person.DepartmentId);
        command.Parameters.AddWithValue("@name", person.Name);
        command.Parameters.AddWithValue("@job", person.Job);
        command.Parameters.AddWithValue("@salary", person.Salary);
        command.ExecuteNonQuery();
    }

    public void Delete(long id)
    {
        using SQLiteCommand command = new SQLiteCommand("DELETE FROM Employee WHERE Id=@id", db);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        db.Dispose();
    }
}

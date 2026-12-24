namespace Staff;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        string folder = AppContext.BaseDirectory;
        string path = Path.Combine(folder, "staff.db");
        using StaffStore store = new StaffStore(path);

        StaffForm form = new StaffForm(store);
        Application.Run(form);
    }
}

public class StaffForm : Form
{
    readonly ComboBox division = new ComboBox();
    readonly ComboBox department = new ComboBox();
    readonly TextBox nameBox = new TextBox();
    readonly TextBox job = new TextBox();
    readonly NumericUpDown salary = new NumericUpDown()
    {
        Maximum = 10_000_000,
        ThousandsSeparator = true
    };
    readonly DataGridView people = MakeGrid();
    readonly DataGridView report = MakeGrid();
    readonly IStaffStore store;
    readonly Personnel personnel;
    readonly CheckBox sort = new CheckBox();
    long selectedId;

    static DataGridView MakeGrid()
    {
        DataGridView grid = new DataGridView();
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        return grid;
    }

    void Place(Control control, int x, int y, int width, int height = 32)
    {
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
    }

    public StaffForm(IStaffStore store)
    {
        this.store = store;
        personnel = new Personnel(store);

        SetupWindow();
        personnel.Changed += RefreshTables;
        division.DataSource = store.Divisions();
    }

    void SetupWindow()
    {
        Text = "Кадры";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(920, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Place(new Label { Text = "Управление" }, 20, 20, 120);
        Place(division, 145, 17, 260);
        Place(new Label { Text = "Отдел" }, 455, 20, 100);
        Place(department, 560, 17, 340);
        division.DropDownStyle = ComboBoxStyle.DropDownList;
        department.DropDownStyle = ComboBoxStyle.DropDownList;
        division.DisplayMember = "Name";
        department.DisplayMember = "Name";
        Place(people, 20, 62, 880, 204);
        Place(new Label { Text = "ФИО" }, 20, 280, 300);
        Place(new Label { Text = "Должность" }, 380, 280, 290);
        Place(new Label { Text = "Оклад, руб." }, 710, 280, 180);
        Place(nameBox, 20, 310, 340);
        Place(job, 380, 310, 310);
        Place(salary, 710, 310, 190);
        Button add = new Button { Text = "Новая карточка" };
        Button save = new Button { Text = "Сохранить" };
        Button delete = new Button { Text = "Удалить" };
        Place(add, 20, 355, 170, 40);
        Place(save, 205, 355, 150, 40);
        Place(delete, 370, 355, 150, 40);
        Place(new Label { Text = "Статистика по отделам управления · суммы в рублях" }, 20, 417, 850);
        Place(report, 20, 450, 880, 190);

        sort.Text = "По убыванию фонда";
        Place(sort, 620, 410, 280);

        add.Click += (sender, e) => ClearCard();
        save.Click += (sender, e) => SaveCard();
        delete.Click += (sender, e) => DeleteCard();
        people.CellClick += (sender, e) => SelectEmployee(e.RowIndex);
        division.SelectedIndexChanged += (sender, e) => LoadDepartments();
        department.SelectedIndexChanged += (sender, e) => RefreshTables();
        sort.CheckedChanged += (sender, e) => ChangeOrder();
    }

    void LoadDepartments()
    {
        if (division.SelectedItem is not Division current)
            return;

        List<Department> departments = store.Departments();
        department.DataSource = departments
            .Where(item => item.DivisionId == current.Id)
            .ToList();
    }

    void ChangeOrder()
    {
        if (sort.Checked)
            personnel.Order = new ByTotal();
        else
            personnel.Order = new ByCode();

        if (division.SelectedItem is Division current)
            ShowReport(current.Id);
    }

    void SelectEmployee(int rowIndex)
    {
        if (rowIndex < 0)
            return;

        DataGridViewRow row = people.Rows[rowIndex];
        Employee person = (Employee)row.DataBoundItem;
        selectedId = person.Id;
        nameBox.Text = person.Name;
        job.Text = person.Job;
        salary.Value = person.Salary;
    }

    void DeleteCard()
    {
        if (selectedId == 0)
            return;

        DialogResult answer = MessageBox.Show(
            "Удалить запись?", "Кадры", MessageBoxButtons.YesNo);

        if (answer == DialogResult.Yes)
            personnel.Delete(selectedId);
    }

    void ClearCard()
    {
        selectedId = 0;
        nameBox.Clear();
        job.Clear();
        salary.Value = 0;
        people.ClearSelection();
    }

    void SaveCard()
    {
        if (department.SelectedItem is not Department current)
            return;

        try
        {
            int amount = (int)salary.Value;
            Employee person = new Employee(
                selectedId, current.Id, nameBox.Text, job.Text, amount);

            personnel.Save(person);
        }
        catch (ArgumentException error)
        {
            MessageBox.Show(error.Message);
        }
    }

    void RefreshTables()
    {
        if (department.SelectedItem is not Department current)
            return;

        people.DataSource = store.Employees()
            .Where(p => p.DepartmentId == current.Id)
            .ToList();
        people.Columns[0].Visible = false;
        people.Columns[1].Visible = false;
        people.Columns[2].HeaderText = "ФИО";
        people.Columns[3].HeaderText = "Должность";
        people.Columns[4].HeaderText = "Оклад";

        ShowReport(current.DivisionId);
        ClearCard();
    }

    void ShowReport(long divisionId)
    {
        report.DataSource = personnel.Report(divisionId);
        string[] titles = { "Отдел", "Численность", "Фонд окладов", "Средний оклад" };
        for (int i = 0; i < titles.Length; i++)
            report.Columns[i].HeaderText = titles[i];
    }
}

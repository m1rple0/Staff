namespace Staff;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var store = new StaffStore(Path.Combine(AppContext.BaseDirectory, "staff.db"));
        Application.Run(new StaffForm(store));
    }
}

public class StaffForm : Form
{
    readonly ComboBox division = new();
    readonly ComboBox department = new();
    readonly TextBox nameBox = new();
    readonly TextBox job = new();
    readonly NumericUpDown salary = new() { Maximum = 10000000, ThousandsSeparator = true };
    readonly DataGridView people = MakeGrid();
    readonly DataGridView report = MakeGrid();
    readonly IStaffStore store;
    readonly Personnel personnel;
    long selectedId;

    static DataGridView MakeGrid() => new()
    {
        ReadOnly = true, AllowUserToAddRows = false, MultiSelect = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect, RowHeadersVisible = false
    };

    void Place(Control control, int x, int y, int width, int height = 32)
    {
        control.SetBounds(x, y, width, height);
        Controls.Add(control);
    }

    public StaffForm(IStaffStore store)
    {
        this.store = store;
        personnel = new Personnel(store);
        Text = "Кадры";
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(920, 660);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Place(new Label { Text = "Управление" }, 20, 20, 120);
        Place(division, 145, 17, 260);
        Place(new Label { Text = "Отдел" }, 455, 20, 100);
        Place(department, 560, 17, 340);
        division.DropDownStyle = department.DropDownStyle = ComboBoxStyle.DropDownList;
        division.DisplayMember = department.DisplayMember = "Name";
        Place(people, 20, 62, 880, 204);
        Place(new Label { Text = "ФИО" }, 20, 280, 300);
        Place(new Label { Text = "Должность" }, 380, 280, 290);
        Place(new Label { Text = "Оклад, руб." }, 710, 280, 180);
        Place(nameBox, 20, 310, 340);
        Place(job, 380, 310, 310);
        Place(salary, 710, 310, 190);
        var add = new Button { Text = "Новая карточка" };
        var save = new Button { Text = "Сохранить" };
        var delete = new Button { Text = "Удалить" };
        Place(add, 20, 355, 170, 40);
        Place(save, 205, 355, 150, 40);
        Place(delete, 370, 355, 150, 40);
        Place(new Label { Text = "Статистика по отделам управления · суммы в рублях" }, 20, 417, 850);
        Place(report, 20, 450, 880, 190);

        add.Click += (s, e) => ClearCard();
        save.Click += (s, e) => SaveCard();
        delete.Click += (s, e) =>
        {
            if (selectedId != 0 && MessageBox.Show("Удалить запись?", "Кадры",
                MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                personnel.Delete(selectedId);
            }
        };
        people.CellClick += (s, e) =>
        {
            if (e.RowIndex < 0) return;
            var person = (Employee)people.Rows[e.RowIndex].DataBoundItem;
            selectedId = person.Id;
            nameBox.Text = person.Name;
            job.Text = person.Job;
            salary.Value = person.Salary;
        };
        division.SelectedIndexChanged += (s, e) =>
        {
            if (division.SelectedItem is Division current)
                department.DataSource = store.Departments().Where(d => d.DivisionId == current.Id).ToList();
        };
        department.SelectedIndexChanged += (s, e) => RefreshTables();
        var sort = new CheckBox { Text = "По убыванию фонда" };
        Place(sort, 620, 410, 280);
        sort.CheckedChanged += (s, e) =>
        {
            personnel.Order = sort.Checked ? new ByTotal() : new ByCode();
            if (division.SelectedItem is Division current)
                report.DataSource = personnel.Report(current.Id);
        };
        personnel.Changed += RefreshTables;
        division.DataSource = store.Divisions();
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
        if (department.SelectedItem is not Department current) return;
        try
        {
            personnel.Save(new Employee(selectedId, current.Id, nameBox.Text, job.Text, (int)salary.Value));
        }
        catch (ArgumentException error)
        {
            MessageBox.Show(error.Message);
        }
    }

    void RefreshTables()
    {
        if (department.SelectedItem is not Department current) return;
        people.DataSource = store.Employees().Where(p => p.DepartmentId == current.Id).ToList();
        people.Columns[0].Visible = people.Columns[1].Visible = false;
        people.Columns[2].HeaderText = "ФИО";
        people.Columns[3].HeaderText = "Должность";
        people.Columns[4].HeaderText = "Оклад";
        report.DataSource = personnel.Report(current.DivisionId);
        string[] titles = { "Отдел", "Численность", "Фонд окладов", "Средний оклад" };
        for (int i = 0; i < titles.Length; i++)
            report.Columns[i].HeaderText = titles[i];
        ClearCard();
    }
}



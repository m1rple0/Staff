using NUnit.Framework;
using Staff;

[Apartment(ApartmentState.STA)]
public class FormTests
{
    [Test]
    public void OpenStaffForm() //проверяет открытие окна, наличие двух таблиц и их первоначальное заполнение
    {
        using var db = new StaffStore(":memory:");
        using var staff = new StaffForm(db);
        staff.Opacity = 0;
        staff.ShowInTaskbar = false;
        staff.Show();

        var grids = staff.Controls.OfType<DataGridView>().ToList();
        Assert.That(grids.Count, Is.EqualTo(2));
        foreach (var grid in grids)
            Assert.That(grid.Rows.Count, Is.EqualTo(2));

        if (Environment.GetEnvironmentVariable("SAVE_FORMS") == "1")
        {
            using var image = new Bitmap(staff.Width, staff.Height);
            staff.DrawToBitmap(image, new Rectangle(0, 0, staff.Width, staff.Height));
            image.Save("StaffForm.png");
        }
    }
}

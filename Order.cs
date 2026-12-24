namespace Staff;

public interface IReportOrder
{
    IEnumerable<Summary> Sort(IEnumerable<Summary> rows);
}

public class ByCode : IReportOrder
{
    public IEnumerable<Summary> Sort(IEnumerable<Summary> rows)
    {
        return rows;
    }
}

public class ByTotal : IReportOrder
{
    public IEnumerable<Summary> Sort(IEnumerable<Summary> rows)
    {
        return rows
            .OrderByDescending(row => row.Total)
            .ThenBy(row => row.Department);
    }
}

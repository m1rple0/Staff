namespace Staff;

public interface IReportOrder
{
    IEnumerable<Summary> Sort(IEnumerable<Summary> rows);
}

public class ByCode : IReportOrder
{
    public IEnumerable<Summary> Sort(IEnumerable<Summary> rows) =>
        rows;
}

public class ByTotal : IReportOrder
{
    public IEnumerable<Summary> Sort(IEnumerable<Summary> rows) =>
        rows.OrderByDescending(r => r.Total).ThenBy(r => r.Department);
}


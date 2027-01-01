namespace Nodbill.Domain.Projects;

/// <summary>Monday to Friday. Public holidays are not known yet.</summary>
public static class WorkingDays
{
    public static DateOnly Add(DateOnly date, int days)
    {
        for (; days > 0; days--)
            do date = date.AddDays(1); while (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        return date;
    }

    /// <summary>After today, up to and with the last day. None when that day has passed.</summary>
    public static int Left(DateOnly today, DateOnly last)
    {
        var days = 0;
        for (var date = today.AddDays(1); date <= last; date = date.AddDays(1))
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) days++;
        return days;
    }
}

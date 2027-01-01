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
}

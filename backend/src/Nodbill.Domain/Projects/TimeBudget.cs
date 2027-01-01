namespace Nodbill.Domain.Projects;

public enum TimeLevel { Ok, Low, Full, Over }

/// <summary>Agreed hours against used hours. It only warns: an overrun never changes a price.</summary>
public record TimeBudget(decimal Planned, decimal Used)
{
    public decimal Left => Math.Max(0, Planned - Used);
    public decimal Over => Math.Max(0, Used - Planned);
    public TimeLevel Level => Used > Planned ? TimeLevel.Over : Used == Planned ? TimeLevel.Full : Used >= Planned * 0.75m ? TimeLevel.Low : TimeLevel.Ok;

    /// <summary>Without agreed hours there is nothing to compare with.</summary>
    public static TimeBudget? Of(decimal? planned, decimal? used) => planned is > 0 && used is { } hours ? new(planned.Value, hours) : null;
}

namespace NewAPIHelper.Windows.Models;

internal sealed class QuotaSnapshot
{
    public string PlanName { get; init; } = "默认套餐";
    public decimal Remaining { get; init; }
    public decimal Used { get; init; }
    public decimal Total { get; init; }
    public string Unit { get; init; } = "$";
    public DateTimeOffset FetchedAt { get; init; } = DateTimeOffset.Now;

    public int UsedPercent
    {
        get
        {
            if (Total <= 0) return 0;
            return Math.Clamp((int)Math.Round(Used / Total * 100m), 0, 100);
        }
    }
}

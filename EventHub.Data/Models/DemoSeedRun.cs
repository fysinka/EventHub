using System.ComponentModel.DataAnnotations;

namespace EventHub.Data.Models;

public sealed class DemoSeedRun
{
    [MaxLength(100)]
    public string Id { get; set; } = null!;

    public DateTime AppliedOnUtc { get; set; }
}

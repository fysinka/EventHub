namespace EventHub.Common.Constants;

public static class DemoEventImages
{
    private static readonly string[] Covers =
    [
        "music", "sports", "education", "technology", "art",
        "business", "festival", "food", "gaming", "community"
    ];

    public static string ForCategory(int categoryNumber) => PathFor(Covers[categoryNumber - 1]);

    public static bool IsLocalPath(string path) => Covers.Any(cover => path == PathFor(cover));

    private static string PathFor(string cover) => $"~/images/events/demo-{cover}.jpg";
}

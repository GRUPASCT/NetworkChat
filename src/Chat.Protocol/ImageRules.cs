namespace Chat.Protocol;

public static class ImageRules
{
    public const int MaxBytes = 5 * 1024 * 1024;

    private static readonly string[] AllowedExtensions = { ".png", ".jpg", ".jpeg" };

    public static bool IsAllowedFileName(string fileName)
    {
        return AllowedExtensions.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);
    }
}

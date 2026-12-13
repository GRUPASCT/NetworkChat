namespace Chat.Server.Storage;

public sealed class FileImageStore : IImageStore
{
    private readonly string _directory;

    public FileImageStore(string directory)
    {
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public void Save(Guid id, string fileName, byte[] data)
    {
        File.WriteAllBytes(PathFor(id, fileName), data);
    }

    public byte[]? Load(Guid id, string fileName)
    {
        var path = PathFor(id, fileName);
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    public void Delete(Guid id, string fileName)
    {
        var path = PathFor(id, fileName);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private string PathFor(Guid id, string fileName)
    {
        return Path.Combine(_directory, id.ToString("N") + Path.GetExtension(fileName).ToLowerInvariant());
    }
}

namespace Chat.Server.Storage;

public interface IImageStore
{
    void Save(Guid id, string fileName, byte[] data);

    byte[]? Load(Guid id, string fileName);

    void Delete(Guid id, string fileName);
}

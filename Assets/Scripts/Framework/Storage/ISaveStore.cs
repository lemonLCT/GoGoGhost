public interface ISaveStore
{
    void Write(string fileName, string json);
    bool TryReadPrimary(string fileName, out string json);
    bool TryReadBackup(string fileName, out string json);
    void Delete(string fileName);
}

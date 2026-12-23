using System.IO;

// 本地 JSON 文件存储器，负责主文件、临时文件、备份读取和删除
public sealed class LocalSaveStore : ISaveStore
{
    private readonly string rootDirectory;      // 根目录

    public LocalSaveStore(string rootDirectory)
    {
        // 确保根目录存在，如果不存在则创建
        this.rootDirectory = rootDirectory;
        Directory.CreateDirectory(rootDirectory);
    }

    // 写入 JSON 数据到主文件，并创建备份和临时文件
    public void Write(string fileName, string json)
    {
        string primaryPath = GetPrimaryPath(fileName);
        string backupPath = primaryPath + ".bak";
        string temporaryPath = primaryPath + ".tmp";

        File.WriteAllText(temporaryPath, json);

        if (File.Exists(primaryPath))
        {
            File.Copy(primaryPath, backupPath, true);
        }

        File.Copy(temporaryPath, primaryPath, true);
        File.Delete(temporaryPath);
    }

    // 尝试读取主文件
    public bool TryReadPrimary(string fileName, out string json)
    {
        return TryReadFile(GetPrimaryPath(fileName), out json);
    }

    // 尝试读取备份文件
    public bool TryReadBackup(string fileName, out string json)
    {
        return TryReadFile(GetPrimaryPath(fileName) + ".bak", out json);
    }
    // 删除指定文件
    public void Delete(string fileName)
    {
        DeleteFile(GetPrimaryPath(fileName));
        DeleteFile(GetPrimaryPath(fileName) + ".bak");
        DeleteFile(GetPrimaryPath(fileName) + ".tmp");
    }
    // 获取主文件路径
    private string GetPrimaryPath(string fileName)
    {
        return Path.Combine(rootDirectory, fileName);
    }

    // 尝试读取文件
    private static bool TryReadFile(string path, out string content)
    {
        if (!File.Exists(path))
        {
            content = null;
            return false;
        }

        content = File.ReadAllText(path);
        return true;
    }

    private static void DeleteFile(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }
}
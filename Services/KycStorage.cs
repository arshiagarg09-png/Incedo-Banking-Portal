namespace WmBankingPortal.Services;

public interface IKycStorage
{
    Task<string[]> ListAsync(int applicationId);
    Task SaveAsync(int applicationId, Guid fileId, byte[] bytes);
    Task<byte[]?> ReadAsync(int applicationId, Guid fileId);
}

public class LocalKycStorage(IWebHostEnvironment environment) : IKycStorage
{
    private string Folder(int applicationId) =>
        Path.Combine(environment.ContentRootPath, "PrivateKyc", applicationId.ToString());

    public Task<string[]> ListAsync(int applicationId)
    {
        var folder = Folder(applicationId);
        var files = Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.png").Select(path => Path.GetFileName(path)).ToArray()
            : Array.Empty<string>();

        return Task.FromResult(files);
    }

    public Task SaveAsync(int applicationId, Guid fileId, byte[] bytes)
    {
        var folder = Folder(applicationId);
        Directory.CreateDirectory(folder);
        return File.WriteAllBytesAsync(Path.Combine(folder, $"{fileId:N}.png"), bytes);
    }

    public async Task<byte[]?> ReadAsync(int applicationId, Guid fileId)
    {
        var path = Path.Combine(Folder(applicationId), $"{fileId:N}.png");
        return File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
    }
}
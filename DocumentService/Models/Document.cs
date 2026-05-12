namespace DocumentService.Models;

public class Document
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}

public class DocumentStorage
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public bool Initialized { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

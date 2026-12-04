namespace CAR.Domain.Entities;

public sealed class CarAttachment
{
    public Guid Id { get; set; }
    public Guid CarId { get; set; }
    public Guid UploadedByUserId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public string Extension { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public bool IsDeleted { get; set; }
    public Guid? DeletedByUserId { get; set; }
    public DateTime UploadedUtc { get; set; }
    public DateTime? DeletedUtc { get; set; }
}

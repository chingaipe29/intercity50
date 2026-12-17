using LusakaBusTerminus.Domain.Common;
using LusakaBusTerminus.Domain.Enums;

namespace LusakaBusTerminus.Domain.Entities;

public class BusDocument : BaseEntity
{
    private BusDocument() { }

    public Guid BusId { get; private set; }
    public Bus Bus { get; private set; } = null!;

    public BusDocumentType Type { get; private set; }
    public string DocumentNumber { get; private set; } = null!;
    public DateTime IssueDate { get; private set; }
    public DateTime ExpiryDate { get; private set; }
    public string? FileUrl { get; private set; }

    public bool IsValid => IsValidOn(DateTime.UtcNow);

    internal static BusDocument Create(Guid busId, BusDocumentType type, string documentNumber,
        DateTime issueDate, DateTime expiryDate, string? fileUrl)
    {
        Guard.Against(expiryDate.Date <= issueDate.Date, "Expiry date must be after the issue date.");

        return new BusDocument
        {
            BusId = busId,
            Type = type,
            DocumentNumber = Guard.NotEmpty(documentNumber, "Document number", 100),
            IssueDate = issueDate,
            ExpiryDate = expiryDate,
            FileUrl = Guard.OptionalText(fileUrl, "File URL", 500)
        };
    }

    public bool IsValidOn(DateTime date) =>
        date.Date >= IssueDate.Date && date.Date <= ExpiryDate.Date;

    public int DaysUntilExpiry(DateTime? from = null) =>
        (ExpiryDate.Date - (from ?? DateTime.UtcNow).Date).Days;

    public bool IsExpiringSoon(int withinDays = 30) =>
        IsValid && DaysUntilExpiry() <= withinDays;

    public void AttachFile(string fileUrl) =>
        FileUrl = Guard.NotEmpty(fileUrl, "File URL", 500);
}

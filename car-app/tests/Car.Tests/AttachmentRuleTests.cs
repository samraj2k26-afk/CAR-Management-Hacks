using System.IO.Compression;
using Car.Domain;
using Xunit;

namespace Car.Tests;

/// <summary>From FR-50, FR-51, FR-53..56 and US-07.</summary>
public class AttachmentRuleTests
{
    static MemoryStream Bytes(params byte[] b) => new(b);
    static MemoryStream Pdf() => new("%PDF-1.7\n..."u8.ToArray());
    static MemoryStream Zip(params string[] entries)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var e in entries) z.CreateEntry(e).Open().Dispose();
        ms.Position = 0;
        return ms;
    }

    [Fact] public void Real_pdf_is_accepted() => Assert.True(FileRules.Validate("report.pdf", 100, Pdf()).Ok);
    [Fact] public void Real_png_is_accepted() => Assert.True(FileRules.Validate("a.PNG", 50, Bytes(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0)).Ok);
    [Fact] public void Real_jpg_is_accepted() => Assert.True(FileRules.Validate("a.jpg", 50, Bytes(0xFF, 0xD8, 0xFF, 0xE0, 0)).Ok);
    [Fact] public void Real_heic_is_accepted() =>
        Assert.True(FileRules.Validate("a.heic", 50, Bytes(0, 0, 0, 24, (byte)'f', (byte)'t', (byte)'y', (byte)'p', (byte)'h', (byte)'e', (byte)'i', (byte)'c')).Ok);
    [Fact] public void Real_docx_is_accepted() => Assert.True(FileRules.Validate("a.docx", 100, Zip("[Content_Types].xml", "word/document.xml")).Ok);
    [Fact] public void Real_xlsx_is_accepted() => Assert.True(FileRules.Validate("a.xlsx", 100, Zip("[Content_Types].xml", "xl/workbook.xml")).Ok);
    [Fact] public void Real_pptx_is_accepted() => Assert.True(FileRules.Validate("a.pptx", 100, Zip("[Content_Types].xml", "ppt/presentation.xml")).Ok);
    [Fact] public void Text_and_csv_are_accepted()
    {
        Assert.True(FileRules.Validate("n.txt", 5, new MemoryStream("hello"u8.ToArray())).Ok);
        Assert.True(FileRules.Validate("n.csv", 9, new MemoryStream("a,b\n1,2\n"u8.ToArray())).Ok);
    }

    [Theory]
    [InlineData("tool.exe")]
    [InlineData("script.ps1")]
    [InlineData("page.html")]
    [InlineData("noextension")]
    [InlineData("archive.pdf.exe")]
    public void Disallowed_types_are_rejected(string name)
    {
        var r = FileRules.Validate(name, 100, Pdf());
        Assert.False(r.Ok);
        Assert.Contains("not allowed", r.Error);
    }

    [Fact] // US-07: a file renamed to .pdf that isn't a PDF
    public void Renamed_file_fails_the_content_check()
    {
        var exe = Bytes((byte)'M', (byte)'Z', 0x90, 0, 3, 0, 0, 0);
        Assert.False(FileRules.Validate("invoice.pdf", 8, exe).Ok);
        Assert.False(FileRules.Validate("photo.png", 8, exe).Ok);
        Assert.False(FileRules.Validate("sheet.xlsx", 8, exe).Ok);
        Assert.False(FileRules.Validate("notes.txt", 8, exe).Ok);
    }

    [Fact] public void A_zip_without_office_parts_is_not_a_docx() =>
        Assert.False(FileRules.Validate("a.docx", 100, Zip("readme.txt")).Ok);

    [Fact] public void A_docx_that_is_really_an_xlsx_is_rejected() =>
        Assert.False(FileRules.Validate("a.docx", 100, Zip("[Content_Types].xml", "xl/workbook.xml")).Ok);

    [Fact] // boundary: 25 MB exactly is allowed, one byte more is not
    public void Size_boundary_is_25_MB()
    {
        Assert.Equal(25L * 1024 * 1024, FileRules.MaxBytes);
        Assert.True(FileRules.Validate("a.pdf", FileRules.MaxBytes, Pdf()).Ok);
        var r = FileRules.Validate("a.pdf", FileRules.MaxBytes + 1, Pdf());
        Assert.False(r.Ok);
        Assert.Contains("25 MB", r.Error);
        Assert.False(FileRules.Validate("a.pdf", 0, Pdf()).Ok);
    }

    [Fact] public void Limit_is_twenty_files_per_car() => Assert.Equal(20, FileRules.MaxFilesPerCar);

    [Theory]
    [InlineData(@"..\..\windows\evil.pdf", "evil.pdf")]
    [InlineData("/etc/passwd", "passwd")]
    [InlineData("a\u0000b.pdf", "ab.pdf")]
    public void Display_name_never_keeps_a_path(string input, string expected) =>
        Assert.Equal(expected, FileRules.CleanDisplayName(input));

    // Who may add / remove: requirements section 1 (Attachments)
    static readonly Guid Ini = Guid.NewGuid(), Own = Guid.NewGuid(), Other = Guid.NewGuid();
    static CarRecord Car(CarStatus s) => new() { InitiatorId = Ini, OwnerId = Own, Status = s };

    [Fact] public void Initiator_owner_and_any_approver_can_add()
    {
        Assert.True(AccessRules.CanAddAttachment(Car(CarStatus.Open), new(Ini, CarRole.Initiator)));
        Assert.True(AccessRules.CanAddAttachment(Car(CarStatus.Open), new(Own, CarRole.Owner)));
        Assert.True(AccessRules.CanAddAttachment(Car(CarStatus.Open), new(Other, CarRole.Approver)));
    }

    [Fact] public void Unrelated_user_and_no_role_cannot_add()
    {
        Assert.False(AccessRules.CanAddAttachment(Car(CarStatus.Open), new(Other, CarRole.Owner)));
        Assert.False(AccessRules.CanAddAttachment(Car(CarStatus.Open), new(Ini, CarRole.None)));
    }

    [Theory]
    [InlineData(CarStatus.Closed)]
    [InlineData(CarStatus.Cancelled)]
    public void Attachments_are_read_only_once_final(CarStatus s)
    {
        Assert.False(AccessRules.CanAddAttachment(Car(s), new(Ini, CarRole.Approver)));
        Assert.False(AccessRules.CanRemoveAttachment(Car(s), new(Ini, CarRole.Approver), Ini));
    }

    [Fact] public void Only_uploader_or_approver_can_remove()
    {
        Assert.True(AccessRules.CanRemoveAttachment(Car(CarStatus.Open), new(Own, CarRole.Owner), Own));
        Assert.True(AccessRules.CanRemoveAttachment(Car(CarStatus.Open), new(Other, CarRole.Approver), Own));
        Assert.False(AccessRules.CanRemoveAttachment(Car(CarStatus.Open), new(Ini, CarRole.Initiator), Own));
    }
}

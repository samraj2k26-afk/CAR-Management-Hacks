using System.IO.Compression;

namespace Car.Domain;

public sealed record FileCheck(bool Ok, string? Error, string? ContentType = null);

/// <summary>FR-50/51: size, extension allow-list AND content (magic byte) check.</summary>
public static class FileRules
{
    public const long MaxBytes = 25L * 1024 * 1024;
    public const int MaxFilesPerCar = 20;

    static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png", [".heic"] = "image/heic",
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".txt"] = "text/plain", [".csv"] = "text/csv",
    };

    static readonly string[] HeicBrands = ["heic", "heix", "hevc", "hevx", "heim", "heis", "mif1", "msf1"];

    public static string AllowedList => "JPG, PNG, HEIC, PDF, DOCX, XLSX, PPTX, TXT, CSV";

    public static FileCheck Validate(string fileName, long size, Stream content)
    {
        if (size <= 0) return new(false, "The file is empty.");
        if (size > MaxBytes) return new(false, "The file is larger than 25 MB.");
        var ext = Path.GetExtension(fileName ?? "");
        if (string.IsNullOrEmpty(ext) || !Types.TryGetValue(ext, out var contentType))
            return new(false, $"This file type is not allowed. Allowed types: {AllowedList}.");
        if (!content.CanSeek) return new(false, "The file could not be checked.");

        content.Position = 0;
        var header = new byte[16];
        var read = ReadFully(content, header);
        content.Position = 0;

        var ok = ext.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            ".pdf" => read >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
            ".heic" => read >= 12 && header.AsSpan(4, 4).SequenceEqual("ftyp"u8)
                       && HeicBrands.Contains(System.Text.Encoding.ASCII.GetString(header, 8, 4)),
            ".docx" => IsOoxml(content, "word/"),
            ".xlsx" => IsOoxml(content, "xl/"),
            ".pptx" => IsOoxml(content, "ppt/"),
            ".txt" or ".csv" => IsPlainText(content),
            _ => false
        };
        content.Position = 0;
        return ok ? new(true, null, contentType) : new(false, "The file content does not match its file type.");
    }

    static int ReadFully(Stream s, byte[] buf)
    {
        int total = 0, n;
        while (total < buf.Length && (n = s.Read(buf, total, buf.Length - total)) > 0) total += n;
        return total;
    }

    static bool IsOoxml(Stream s, string folder)
    {
        try
        {
            s.Position = 0;
            using var zip = new ZipArchive(s, ZipArchiveMode.Read, leaveOpen: true);
            return zip.Entries.Any(e => e.FullName == "[Content_Types].xml") &&
                   zip.Entries.Any(e => e.FullName.StartsWith(folder, StringComparison.Ordinal));
        }
        catch (InvalidDataException) { return false; }
    }

    static bool IsPlainText(Stream s)
    {
        s.Position = 0;
        var buf = new byte[8192];
        var n = ReadFully(s, buf);
        for (var i = 0; i < n; i++)
        {
            var b = buf[i];
            if (b == 0 || (b < 32 && b is not (9 or 10 or 13))) return false;
        }
        return true;
    }

    /// <summary>Display name only. Never used as a storage path.</summary>
    public static string CleanDisplayName(string name)
    {
        var n = Path.GetFileName((name ?? "file").Replace('\\', '/'));
        n = new string(n.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (n.Length == 0) n = "file";
        return n.Length > 200 ? n[^200..] : n;
    }
}

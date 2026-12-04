using System.IO.Compression;
using System.Text;
using System.Xml.Linq;

namespace Car.Domain;

public static class EvidenceRules
{
    public const long MaximumBytes = 25L * 1024 * 1024;
    public const int MaximumFiles = 20;
    public static readonly IReadOnlyDictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".heic"] = "image/heic",
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".txt"] = "text/plain",
        [".csv"] = "text/csv"
    };
    public static async Task<string> ValidateAsync(string fileName, long size, Stream content, CancellationToken ct = default)
    {
        if (size <= 0 || size > MaximumBytes)
            throw new InvalidDataException("Files must be between 1 byte and 25 MB.");
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (!Types.TryGetValue(ext, out var type))
            throw new InvalidDataException("File type is not allowed.");
        var prefix = new byte[32];
        var count = await content.ReadAtLeastAsync(prefix, 16, false, ct);
        bool valid = ext switch
        {
            ".jpg" or ".jpeg" => count >= 4 && prefix[0] == 0xff && prefix[1] == 0xd8 && prefix[2] == 0xff,
            ".png" => count >= 24 && prefix.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) && Encoding.ASCII.GetString(prefix, 12, 4) == "IHDR" && size >= 45,
            ".heic" => count >= 16 && Encoding.ASCII.GetString(prefix, 4, 4) == "ftyp" && new[] { "heic", "heix", "hevc", "hevx", "mif1" }.Contains(Encoding.ASCII.GetString(prefix, 8, 4)),
            ".pdf" => count >= 8 && Encoding.ASCII.GetString(prefix, 0, 5) == "%PDF-",
            ".docx" or ".xlsx" or ".pptx" => count >= 4 && prefix[0] == 80 && prefix[1] == 75 && prefix[2] == 3 && prefix[3] == 4,
            ".txt" or ".csv" => true,
            _ => false
        };
        if (!valid)
            throw new InvalidDataException("The file contents do not match the extension.");
        if (ext is ".txt" or ".csv")
        {
            using var combined = new PrefixStream(prefix.AsMemory(0, count), content);
            using var reader = new StreamReader(combined, new UTF8Encoding(false, true), true, 4096, true);
            try
            {
                char[] chars = new char[4096];
                int read;
                while ((read = await reader.ReadAsync(chars.AsMemory(), ct)) > 0)
                    if (chars.AsSpan(0, read).ContainsAnyExceptInRange(' ', '\uffff') && chars.Take(read).Any(c => char.IsControl(c) && c is not '\r' and not '\n' and not '\t'))
                        throw new InvalidDataException("Text/CSV must contain valid text, not binary data.");
            }
            catch (DecoderFallbackException) { throw new InvalidDataException("Text/CSV must be valid UTF-8 text."); }
        }
        if (ext is ".docx" or ".xlsx" or ".pptx")
        {
            using var combined = new PrefixStream(prefix.AsMemory(0, count), content);
            try
            {
                if (content.CanSeek)
                    content.Position = 0;
                using var zip = new ZipArchive(content.CanSeek ? content : combined, ZipArchiveMode.Read, true);
                var expected = ext switch
                {
                    ".docx" => "word/document.xml",
                    ".xlsx" => "xl/workbook.xml",
                    _ => "ppt/presentation.xml"
                };
                if (zip.Entries.Count > 2000 || zip.Entries.Sum(e => e.Length) > 100 * 1024 * 1024L || zip.GetEntry("[Content_Types].xml") is null || zip.GetEntry(expected) is null)
                    throw new InvalidDataException("Not a supported Office document.");
                var xml = zip.GetEntry(expected)!;
                if (xml.Length > 10 * 1024 * 1024)
                    throw new InvalidDataException("Office XML exceeds validation limit.");
                using var xmlStream = xml.Open();
                using var xmlReader = System.Xml.XmlReader.Create(xmlStream, new()
                {
                    DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                    XmlResolver = null,
                    MaxCharactersInDocument = 10 * 1024 * 1024
                });
                _ = XDocument.Load(xmlReader);
            }
            catch (Exception e) when (e is InvalidDataException or System.Xml.XmlException) { throw new InvalidDataException("Invalid or renamed Office document."); }
        }
        return type;
    }
    private sealed class PrefixStream(ReadOnlyMemory<byte> prefix, Stream tail) : Stream
    {
        private int offset;
        public override int Read(byte[] buffer, int start, int count)
        {
            if (offset < prefix.Length)
            {
                int n = Math.Min(count, prefix.Length - offset);
                prefix.Span.Slice(offset, n).CopyTo(buffer.AsSpan(start, n));
                offset += n;
                return n;
            }
            return tail.Read(buffer, start, count);
        }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException(); public override long Position
        {
            get => throw new NotSupportedException(); set => throw new NotSupportedException();
        }
        public override void Flush()
        {
        }
        public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException(); public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }
}

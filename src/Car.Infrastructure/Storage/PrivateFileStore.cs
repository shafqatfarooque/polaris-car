using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Car.Domain;
namespace Car.Api.Infrastructure.Storage;

public sealed class PrivateFileStore(IDataProtectionProvider protection, IConfiguration config) : IAttachmentStore
{
    private string Root => Path.GetFullPath(config["Evidence:Root"] ?? Path.Combine(AppContext.BaseDirectory, "private-evidence"));
    public bool Ready
    {
        get
        {
            try
            {
                Directory.CreateDirectory(Root);
                return Directory.Exists(Root);
            }
            catch { return false; }
        }
    }
    public async Task<StoredEvidence> WriteAsync(Stream input, CancellationToken ct)
    {
        Directory.CreateDirectory(Root);
        var key = Guid.NewGuid().ToString("N");
        var path = Path.Combine(Root, key);
        long size = 0;
        int index = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        try
        {
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true))
            {
                var buffer = new byte[65536];
                int count;
                while ((count = await input.ReadAsync(buffer, ct)) > 0)
                {
                    size += count;
                    if (size > EvidenceRules.MaximumBytes)
                        throw new InvalidDataException("File exceeds 20 MB.");
                    hash.AppendData(buffer, 0, count);
                    var encrypted = Protector(key, index++).Protect(buffer.AsSpan(0, count).ToArray());
                    await Frame(output, encrypted, ct);
                }
                await Frame(output, Protector(key, index).Protect([]), ct);
            }
            return new(key, size, Convert.ToHexString(hash.GetHashAndReset()));
        }
        catch { File.Delete(path); throw; }
    }
    private static async Task Frame(Stream output, byte[] bytes, CancellationToken ct)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, bytes.Length);
        await output.WriteAsync(length, ct);
        await output.WriteAsync(bytes, ct);
    }
    private IDataProtector Protector(string key, int index) => protection.CreateProtector("CAR-evidence-v1", key, index.ToString(System.Globalization.CultureInfo.InvariantCulture));
    public void Discard(string key)
    {
        if (!Guid.TryParseExact(key, "N", out _))
            throw new InvalidDataException("Invalid evidence reference.");
        File.Delete(Path.Combine(Root, key));
    }
    public Stream Open(string key)
    {
        if (!Guid.TryParseExact(key, "N", out _))
            throw new InvalidDataException("Invalid evidence reference.");
        return new DecryptingStream(new FileStream(Path.Combine(Root, key), FileMode.Open, FileAccess.Read, FileShare.Read), index => Protector(key, index));
    }
    private sealed class DecryptingStream(Stream input, Func<int, IDataProtector> protector) : Stream
    {
        private byte[] chunk = []; private int offset, index; private bool done;
        private long position; private long? total;
        private readonly List<(long Physical, long Plain, int Size)> frames = [];
        private void IndexFrames()
        {
            if (total.HasValue)
                return;
            var saved = input.Position;
            try
            {
                input.Position = 0;
                long plain = 0;
                var frameIndex = 0;
                Span<byte> header = stackalloc byte[4];
                while (true)
                {
                    var physical = input.Position;
                    input.ReadExactly(header);
                    var length = BinaryPrimitives.ReadInt32LittleEndian(header);
                    if (length is < 16 or > 70000)
                        throw new InvalidDataException("Invalid encrypted evidence.");
                    var encrypted = new byte[length];
                    input.ReadExactly(encrypted);
                    var bytes = protector(frameIndex++).Unprotect(encrypted);
                    if (bytes.Length == 0)
                    {
                        if (input.ReadByte() != -1)
                            throw new InvalidDataException("Unexpected trailing evidence data.");
                        total = plain;
                        break;
                    }
                    frames.Add((physical, plain, bytes.Length));
                    plain += bytes.Length;
                    if (plain > EvidenceRules.MaximumBytes)
                        throw new InvalidDataException("Evidence exceeds validation limit.");
                }
            }
            catch { frames.Clear(); throw; }
            finally { input.Position = saved; }
        }
        public override long Seek(long value, SeekOrigin origin)
        {
            IndexFrames();
            var target = origin switch
            {
                SeekOrigin.Begin => value,
                SeekOrigin.Current => position + value,
                SeekOrigin.End => total!.Value + value,
                _ => throw new ArgumentOutOfRangeException(nameof(origin))
            };
            if (target < 0 || target > total!.Value)
                throw new IOException("Invalid evidence seek.");
            position = target;
            chunk = [];
            offset = 0;
            done = target == total.Value;
            if (!done)
            {
                var frame = frames.FindIndex(f => target >= f.Plain && target < f.Plain + f.Size);
                input.Position = frames[frame].Physical;
                index = frame;
                var skip = (int)(target - frames[frame].Plain);
                var discard = new byte[skip];
                if (skip > 0)
                    ReadExactly(discard);
                position = target;
            }
            return position;
        }
        public override int Read(byte[] buffer, int start, int count)
        {
            if (count == 0 || done)
                return 0;
            if (offset == chunk.Length)
            {
                Span<byte> length = stackalloc byte[4];
                input.ReadExactly(length);
                int n = BinaryPrimitives.ReadInt32LittleEndian(length);
                if (n is < 16 or > 70000)
                    throw new InvalidDataException("Invalid encrypted evidence.");
                var encrypted = new byte[n];
                input.ReadExactly(encrypted);
                chunk = protector(index++).Unprotect(encrypted);
                offset = 0;
                if (chunk.Length == 0)
                {
                    done = true;
                    if (input.ReadByte() != -1)
                        throw new InvalidDataException("Unexpected trailing evidence data.");
                    return 0;
                }
            }
            int take = Math.Min(count, chunk.Length - offset);
            chunk.AsSpan(offset, take).CopyTo(buffer.AsSpan(start, take));
            offset += take;
            position += take;
            return take;
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                input.Dispose();
            base.Dispose(disposing);
        }
        public override bool CanRead => true; public override bool CanSeek => true; public override bool CanWrite => false; public override long Length
        {
            get
            {
                IndexFrames();
                return total!.Value;
            }
        }
        public override long Position
        {
            get => position; set => Seek(value, SeekOrigin.Begin);
        }
        public override void Flush()
        {
        }
        public override void SetLength(long v) => throw new NotSupportedException(); public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }
}

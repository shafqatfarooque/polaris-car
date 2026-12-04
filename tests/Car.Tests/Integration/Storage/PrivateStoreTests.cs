using Car.Api;
using Car.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace Car.Tests;

public class PrivateStoreTests
{
    [Fact]
    public async Task FR51_Encrypted_stream_roundtrip_and_discard()
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            byte[] bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(150000);
            var result = await store.WriteAsync(new MemoryStream(bytes), default);
            Assert.Equal(bytes.Length, result.Size);
            Assert.NotEqual(bytes, File.ReadAllBytes(Path.Combine(root, result.Key)));
            using (var opened = store.Open(result.Key))
            {
                using var output = new MemoryStream();
                await opened.CopyToAsync(output);
                Assert.Equal(bytes, output.ToArray());
            }
            store.Discard(result.Key);
            Assert.False(File.Exists(Path.Combine(root, result.Key)));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FR51_Tampered_or_truncated_ciphertext_is_rejected(bool truncate)
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            var result = await store.WriteAsync(new MemoryStream(new byte[150000]), default);
            var path = Path.Combine(root, result.Key);
            var bytes = await File.ReadAllBytesAsync(path);
            if (truncate)
                Array.Resize(ref bytes, bytes.Length - 1);
            else
                bytes[100] ^= 255;
            await File.WriteAllBytesAsync(path, bytes);
            using var opened = store.Open(result.Key);
            await Assert.ThrowsAnyAsync<Exception>(() => opened.CopyToAsync(Stream.Null));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    [Fact]
    public async Task FR50_Over_limit_stream_leaves_no_stored_object()
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            using var input = new MemoryStream(new byte[checked((int)EvidenceRules.MaximumBytes + 1)]);
            await Assert.ThrowsAsync<InvalidDataException>(() => store.WriteAsync(input, default));
            Assert.Empty(Directory.GetFiles(root));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    [Fact]
    public async Task FR50_Exact_size_limit_roundtrips()
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            using var input = new MemoryStream(new byte[checked((int)EvidenceRules.MaximumBytes)]);
            var result = await store.WriteAsync(input, default);
            Assert.Equal(EvidenceRules.MaximumBytes, result.Size);
            using var opened = store.Open(result.Key);
            await opened.CopyToAsync(Stream.Null);
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

    [Fact]
    public async Task FR51_Encrypted_seek_matches_original_across_chunk_boundaries()
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            var original = System.Security.Cryptography.RandomNumberGenerator.GetBytes(200000);
            var stored = await store.WriteAsync(new MemoryStream(original), default);
            using var opened = store.Open(stored.Key);
            Assert.True(opened.CanSeek);
            Assert.Equal(original.Length, opened.Length);
            foreach (var offset in new[] { 65530, 0, 150000, 65536, 199995, 17 })
            {
                opened.Position = offset;
                var buffer = new byte[Math.Min(100, original.Length - offset)];
                opened.ReadExactly(buffer);
                Assert.Equal(original.AsSpan(offset, buffer.Length).ToArray(), buffer);
                Assert.Equal(offset + buffer.Length, opened.Position);
            }
            Assert.Equal(original.Length, opened.Seek(0, SeekOrigin.End));
            Assert.Equal(-1, opened.ReadByte());
            Assert.Equal(original.Length - 1, opened.Seek(-1, SeekOrigin.Current));
            Assert.Equal(original[^1], opened.ReadByte());
            Assert.Throws<IOException>(() => opened.Seek(-1, SeekOrigin.Begin));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }
    [Fact]
    public async Task FR51_Office_zip_validates_directly_from_encrypted_seekable_storage()
    {
        var root = Path.Combine(Path.GetTempPath(), "car-test-" + Guid.NewGuid());
        try
        {
            using var input = new MemoryStream();
            using (var zip = new System.IO.Compression.ZipArchive(input, System.IO.Compression.ZipArchiveMode.Create, true))
            {
                using (var writer = new StreamWriter(zip.CreateEntry("[Content_Types].xml").Open()))
                    await writer.WriteAsync("<Types xmlns='http://schemas.openxmlformats.org/package/2006/content-types'/>");
                using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open()))
                    await writer.WriteAsync("<w:document xmlns:w='http://schemas.openxmlformats.org/wordprocessingml/2006/main'/>");
            }
            input.Position = 0;
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { { "Evidence:Root", root } }).Build();
            var store = new PrivateFileStore(new EphemeralDataProtectionProvider(), config);
            var result = await store.WriteAsync(input, default);
            using var opened = store.Open(result.Key);
            Assert.Equal(EvidenceRules.Types[".docx"], await EvidenceRules.ValidateAsync("synthetic.docx", result.Size, opened));
        }
        finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
    }

}

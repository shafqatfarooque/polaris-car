using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Car.Domain;
namespace Car.Api.Infrastructure.Storage;

public interface IAttachmentStore
{
    Task<StoredEvidence> WriteAsync(Stream input, CancellationToken ct);
    Stream Open(string key);
    void Discard(string key);
    bool Ready
    {
        get;
    }
}
// Authenticated 64 KiB chunks avoid buffering whole uploads or storing plaintext.

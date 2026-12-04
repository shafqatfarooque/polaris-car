using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Car.Domain;
namespace Car.Api;
public sealed record StoredEvidence(string Key,long Size,string Hash);
public interface IAttachmentStore
{
 Task<StoredEvidence> WriteAsync(Stream input,CancellationToken ct);
 Stream Open(string key);
 void Discard(string key);
 bool Ready {get;}
}
// Authenticated 64 KiB chunks avoid buffering whole uploads or storing plaintext.
public sealed class PrivateFileStore(IDataProtectionProvider protection,IConfiguration config) : IAttachmentStore
{
 private string Root => Path.GetFullPath(config["Evidence:Root"]??Path.Combine(AppContext.BaseDirectory,"private-evidence"));
 public bool Ready {get{try{Directory.CreateDirectory(Root);return Directory.Exists(Root);}catch{return false;}}}
 public async Task<StoredEvidence> WriteAsync(Stream input,CancellationToken ct)
 {
  Directory.CreateDirectory(Root);var key=Guid.NewGuid().ToString("N");var path=Path.Combine(Root,key);long size=0;int index=0;
  using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
  try{
   await using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None,65536,true)){
    var buffer=new byte[65536];int count;
    while((count=await input.ReadAsync(buffer,ct))>0){size+=count;if(size>EvidenceRules.MaximumBytes)throw new InvalidDataException("File exceeds 25 MB.");hash.AppendData(buffer,0,count);
     var encrypted=Protector(key,index++).Protect(buffer.AsSpan(0,count).ToArray());await Frame(output,encrypted,ct);
    }
    await Frame(output,Protector(key,index).Protect([]),ct);
   }
   return new(key,size,Convert.ToHexString(hash.GetHashAndReset()));
  }catch{File.Delete(path);throw;}
 }
 private static async Task Frame(Stream output,byte[] bytes,CancellationToken ct){var length=new byte[4];BinaryPrimitives.WriteInt32LittleEndian(length,bytes.Length);await output.WriteAsync(length,ct);await output.WriteAsync(bytes,ct);}
 private IDataProtector Protector(string key,int index)=>protection.CreateProtector("CAR-evidence-v1",key,index.ToString(System.Globalization.CultureInfo.InvariantCulture));
 public void Discard(string key) { if(!Guid.TryParseExact(key,"N",out _)) throw new InvalidDataException("Invalid evidence reference."); File.Delete(Path.Combine(Root,key)); }
 public Stream Open(string key)
 {
  if(!Guid.TryParseExact(key,"N",out _))throw new InvalidDataException("Invalid evidence reference.");
  return new DecryptingStream(new FileStream(Path.Combine(Root,key),FileMode.Open,FileAccess.Read,FileShare.Read),index=>Protector(key,index));
 }
 private sealed class DecryptingStream(Stream input,Func<int,IDataProtector> protector) : Stream
 {
  private byte[] chunk=[];private int offset,index;private bool done;
  public override int Read(byte[] buffer,int start,int count)
  {
   if(count==0||done)return 0;
   if(offset==chunk.Length){Span<byte> length=stackalloc byte[4];input.ReadExactly(length);int n=BinaryPrimitives.ReadInt32LittleEndian(length);
    if(n is <16 or >70000)throw new InvalidDataException("Invalid encrypted evidence.");var encrypted=new byte[n];input.ReadExactly(encrypted);
    chunk=protector(index++).Unprotect(encrypted);offset=0;
    if(chunk.Length==0){done=true;if(input.ReadByte()!=-1)throw new InvalidDataException("Unexpected trailing evidence data.");return 0;}
   }
   int take=Math.Min(count,chunk.Length-offset);chunk.AsSpan(offset,take).CopyTo(buffer.AsSpan(start,take));offset+=take;return take;
  }
  protected override void Dispose(bool disposing){if(disposing)input.Dispose();base.Dispose(disposing);}
  public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;public override long Length=>throw new NotSupportedException();
  public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}public override void Flush(){}public override long Seek(long o,SeekOrigin s)=>throw new NotSupportedException();public override void SetLength(long v)=>throw new NotSupportedException();public override void Write(byte[] b,int o,int c)=>throw new NotSupportedException();
 }
}


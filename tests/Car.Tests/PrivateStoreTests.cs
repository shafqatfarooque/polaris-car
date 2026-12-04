using Car.Api;
using Car.Domain;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Xunit;
namespace Car.Tests;
public class PrivateStoreTests
{
 [Fact]public async Task FR51_Encrypted_stream_roundtrip_and_discard()
 {
  var root=Path.Combine(Path.GetTempPath(),"car-test-"+Guid.NewGuid());
  try {
   var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{{"Evidence:Root",root}}).Build();
   var store=new PrivateFileStore(new EphemeralDataProtectionProvider(),config);
   byte[] bytes=System.Security.Cryptography.RandomNumberGenerator.GetBytes(150000);
   var result=await store.WriteAsync(new MemoryStream(bytes),default);
   Assert.Equal(bytes.Length,result.Size);Assert.NotEqual(bytes,File.ReadAllBytes(Path.Combine(root,result.Key)));
   using(var opened=store.Open(result.Key)){using var output=new MemoryStream();await opened.CopyToAsync(output);Assert.Equal(bytes,output.ToArray());}
   store.Discard(result.Key);Assert.False(File.Exists(Path.Combine(root,result.Key)));
  }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
 }
}

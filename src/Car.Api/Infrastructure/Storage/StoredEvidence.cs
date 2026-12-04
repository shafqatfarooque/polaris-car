using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Car.Domain;
namespace Car.Api.Infrastructure.Storage;

public sealed record StoredEvidence(string Key, long Size, string Hash);

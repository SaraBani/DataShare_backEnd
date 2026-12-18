namespace DataShare.Application.DTOs;

public sealed record FileContent(string Name, long Size, Stream Content);

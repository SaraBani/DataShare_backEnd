namespace DataShare.Domain.Files;

public sealed class FileTag
{
    private FileTag() { } 
    internal FileTag(string label) => Label = label;

    public string Label { get; private set; } = null!;
}

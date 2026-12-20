using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Text.Json;
using ZeroTrace.Contracts;

[TestClass]
public class ContractTests
{
    [TestMethod]
    public void SharedExamples()
    {
        using var doc = JsonDocument.Parse(File.ReadAllText("messages.json"));
        foreach (var example in doc.RootElement.GetProperty("valid").EnumerateArray())
            Assert.IsNotNull(Protocol.Parse(example.GetRawText()));
        foreach (var example in doc.RootElement.GetProperty("invalid").EnumerateArray())
            Assert.ThrowsExactly<JsonException>(() => Protocol.Parse(example.GetRawText()));
    }

    [TestMethod]
    public async Task Frames()
    {
        using var buffer = new MemoryStream();
        await Protocol.Write(buffer, new Hello(1, "hello"), default);
        buffer.Position = 0;
        Assert.IsInstanceOfType<Hello>(await Protocol.Read(buffer, default));
        await Assert.ThrowsExactlyAsync<EndOfStreamException>(() => Protocol.Read(new MemoryStream([1,0,0,0]), default));
        await Assert.ThrowsExactlyAsync<InvalidDataException>(() => Protocol.Read(new MemoryStream([1,0,16,0]), default));
    }
}

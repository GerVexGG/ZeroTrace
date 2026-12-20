using Bcu.ReadAdapter;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class InventoryTests
{
    private sealed class Sample : ICatalog
    {
        public IEnumerable<Guid> Products() => [];
        public void Visit(string scope, string view, Action<Registration> add, Action skipped, CancellationToken token)
        {
            if (scope == "HKCU" && view == "32") throw new UnauthorizedAccessException();
            add(new("key", new() { ["DisplayName"]="Одинаковое имя", ["EstimatedSize"]=12 }));
            add(new("broken", new() { ["DisplayName"]="Сбой", ["NoRemove"]="?" }));
        }
    }

    [TestMethod]
    public void PartialResultKeepsViews()
    {
        var snapshot = RegistryInventory.Scan(new Sample(), _=>{}, default);
        Assert.AreEqual(3, snapshot.Entries.Count);
        Assert.AreEqual(3, snapshot.Entries.DistinctBy(x=>x.Id).Count());
        Assert.IsTrue(snapshot.Entries.All(x => x.EstimatedBytes == "12288"));
        Assert.AreEqual(4, snapshot.Skipped);
        Assert.IsTrue(snapshot.Coverage.Contains("HKCU:32:denied"));
    }

    [TestMethod]
    public void CancelBeforeReading() =>
        Assert.ThrowsExactly<OperationCanceledException>(()=>RegistryInventory.Scan(new Sample(), _=>{}, new CancellationToken(true)));

    [TestMethod, TestCategory("WindowsReadOnly")]
    public void WindowsReadOnly()
    {
        var data = RegistryInventory.Scan(new WindowsCatalog(), _=>{}, default);
        Assert.AreEqual(5, data.Coverage.Count);
        Assert.IsTrue(data.Entries.Count > 0);
        Assert.IsTrue(data.Entries.Any(x=>x.Flags.MsiVerified));
        Console.WriteLine($"Записей {data.Entries.Count}, подтверждено MSI {data.Entries.Count(x=>x.Flags.MsiVerified)}, пропущено {data.Skipped}");
        Console.WriteLine(string.Join(", ", data.Coverage));
    }
}

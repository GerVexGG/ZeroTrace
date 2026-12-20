using Microsoft.VisualStudio.TestTools.UnitTesting;
using Bcu.ReadAdapter;
using ZeroTrace.Contracts;

[TestClass]
public class AdapterTests
{
    private static readonly Guid Product = Guid.Parse("a57b81ec-fd95-4086-8629-7e45330571a8");

    [TestMethod]
    public void RecognizesMsiWithoutCommand()
    {
        var key = new Registration(Product.ToString("B"), new() {
            ["DisplayName"]="Пример", ["DisplayVersion"]="1, 2, 3", ["InstallDate"]="20241502",
            ["EstimatedSize"]="0", ["NoRemove"]=1, ["SystemComponent"]="1", ["ReleaseType"]="Hotfix"
        });
        var item = new RegistryFactory([Product]).Parse(key, "HKLM", "64")!;
        Assert.AreEqual("MSI", item.Kind);
        Assert.AreEqual("2024-02-15", item.InstallDate);
        Assert.AreEqual("1.2.3", item.Version);
        Assert.AreEqual("0", item.EstimatedBytes);
        Assert.AreEqual(new Flags(true,true,true,true), item.Flags);
    }

    [TestMethod]
    public void NoExecutableOrNetworkResolution()
    {
        var key = new Registration("sample", new() {
            ["DisplayName"]="Студия", ["InstallLocation"]=@"\\server\share", ["InstallDate"]="20240231",
            ["UninstallString_hidden"]=@"\\server\share\setup.exe", ["EstimatedSize"]="bad"
        });
        var item = new RegistryFactory([]).Parse(key,"HKCU","32")!;
        Assert.IsNull(item.EstimatedBytes);
        Assert.IsNull(item.InstallDate);
        Assert.IsNull(item.InstallLocation);
        Assert.AreEqual("Win32", item.Kind);
        Assert.IsFalse(System.Text.Json.JsonSerializer.Serialize(item).Contains("server"));
        Assert.IsNull(new RegistryFactory([]).Parse(new Registration("empty",new()),"HKLM","64"));
    }

    [TestMethod]
    public void DependencyTests()
    {
        var names = typeof(RegistryFactory).Assembly.GetReferencedAssemblies().Select(x => x.Name);
        foreach(var name in names)
            Assert.IsTrue(name!.StartsWith("System.") || name is "ZeroTrace.Contracts" or "Microsoft.Win32.Primitives" or "Microsoft.Win32.Registry", name);
    }
}

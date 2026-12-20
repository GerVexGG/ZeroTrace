#nullable enable
using Microsoft.Win32;
using System.ComponentModel;
using System.Security;
using ZeroTrace.Contracts;

namespace Bcu.ReadAdapter;

public interface ICatalog
{
    IEnumerable<Guid> Products();
    void Visit(string scope, string view, Action<Registration> add, Action skipped, CancellationToken token);
}

public sealed class WindowsCatalog : ICatalog
{
    public IEnumerable<Guid> Products() => MsiTools.MsiEnumProducts();

    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "", "BundleProviderKey", "DisplayName", "Publisher", "DisplayVersion", "EstimatedSize",
        "InstallDate", "InstallLocation", "SystemComponent", "NoRemove", "ParentKeyName",
        "ReleaseType", "WindowsInstaller"
    };

    public void Visit(string scope, string view, Action<Registration> add, Action skipped, CancellationToken token)
    {
        // Ветка Wow6432Node выбирается явно, как в BCU. Не применять перенаправление повторно.
        using var root = RegistryKey.OpenBaseKey(scope == "HKCU" ? RegistryHive.CurrentUser : RegistryHive.LocalMachine,
            RegistryView.Registry64);
        using var parent = root.OpenSubKey(view == "64" ? RegistryFactory.RegUninstallersKeyDirect :
            RegistryFactory.RegUninstallersKeyWow, writable: false);
        if (parent == null) return;
        foreach (var name in parent.GetSubKeyNames())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                using var child = parent.OpenSubKey(name, writable: false);
                if (child == null) { skipped(); continue; }
                var data = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                foreach (var field in child.GetValueNames())
                {
                    if (field.Contains("Inno Setup:", StringComparison.Ordinal)) { data[field] = ""; continue; }
                    if (!Allowed.Contains(field) && !field.StartsWith("UninstallString", StringComparison.OrdinalIgnoreCase)
                        && !field.StartsWith("QuietUninstallString", StringComparison.OrdinalIgnoreCase)) continue;
                    var value = child.GetValue(field, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (value is string s && s.Length > 4096) { skipped(); continue; }
                    if (value is string or int or long) data[field] = value;
                }
                add(new Registration(name, data));
            }
            catch (Exception ex) when (RegistryInventory.Recoverable(ex)) { skipped(); }
        }
    }
}

public sealed record InventorySnapshot(List<AppSummary> Entries, List<string> Coverage, int Skipped);

public static class RegistryInventory
{
    internal static bool Recoverable(Exception ex) => ex is IOException or SecurityException or UnauthorizedAccessException
        or Win32Exception or FormatException or OverflowException or ArgumentException or InvalidCastException;

    public static InventorySnapshot Scan(ICatalog catalog, Action<ProgressInfo> progress, CancellationToken token)
    {
        List<string> coverage = [];
        List<AppSummary> entries = [];
        var skipped = 0;
        token.ThrowIfCancellationRequested();
        progress(new("MSI", 0, 5));
        var products = new HashSet<Guid>();
        try
        {
            foreach (var product in catalog.Products())
            {
                token.ThrowIfCancellationRequested();
                products.Add(product);
            }
            coverage.Add("MSI:ok");
        }
        catch (Exception ex) when (Recoverable(ex) || ex is InvalidDataException)
        {
            skipped++;
            coverage.Add("MSI:partial");
        }
        var factory = new RegistryFactory(products);
        foreach (var (scope, view) in new[] { ("HKLM","64"), ("HKCU","64"), ("HKLM","32"), ("HKCU","32") })
        {
            token.ThrowIfCancellationRequested();
            var stage = scope + ":" + view;
            progress(new(stage, coverage.Count, 5));
            var before = skipped;
            try
            {
                catalog.Visit(scope, view, key =>
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (factory.Parse(key, scope, view) is { } app) entries.Add(app);
                    }
                    catch (Exception ex) when (Recoverable(ex)) { skipped++; }
                }, () => skipped++, token);
                coverage.Add(stage + (before == skipped ? ":ok" : ":partial"));
            }
            catch (Exception ex) when (Recoverable(ex))
            {
                skipped++;
                coverage.Add(stage + (ex is UnauthorizedAccessException or SecurityException ? ":denied" : ":partial"));
            }
        }
        token.ThrowIfCancellationRequested();
        progress(new("Ready", 5, 5));
        return new(entries, coverage, skipped);
    }
}

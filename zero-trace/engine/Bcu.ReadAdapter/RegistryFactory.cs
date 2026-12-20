/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Изменено ZERO//TRACE. Выделены только правила чтения и распознавания.
    База и список изменений в docs/PATCHES.md.
*/
using Klocman.Tools;
using ZeroTrace.Contracts;
using System.Globalization;

namespace Bcu.ReadAdapter;

// Снимок значений одной регистрации. Не предоставляет методов доступа к диску.
public sealed class Registration(string name, Dictionary<string,object> values)
{
    public string GetKeyName() => name;
    public IEnumerable<string> GetValueNames() => values.Keys;
    public object GetValue(string key, object fallback) => values.GetValueOrDefault(key ?? "", fallback);
    public string GetStringSafe(string key) => (GetValue(key, null) as string)?.Trim() is {Length: >0} s ? s : null;
}

public sealed partial class RegistryFactory(IEnumerable<Guid> windowsInstallerValidGuids)
{
    public static readonly string RegistryNameBundleProviderKey = "BundleProviderKey";
    public static readonly string RegistryNameDisplayName = "DisplayName";
    public static readonly string RegistryNameDisplayVersion = "DisplayVersion";
    public static readonly string RegistryNameEstimatedSize = "EstimatedSize";
    public static readonly string RegistryNameInstallDate = "InstallDate";
    public static readonly string RegistryNameInstallLocation = "InstallLocation";
    public static readonly string RegistryNameParentKeyName = "ParentKeyName";
    public static readonly string RegistryNamePublisher = "Publisher";
    public static readonly string RegistryNameQuietUninstallString = "QuietUninstallString";
    public static readonly string RegistryNameSystemComponent = "SystemComponent";
    public static readonly string RegistryNameUninstallString = "UninstallString";
    public static readonly string RegistryNameWindowsInstaller = "WindowsInstaller";

    internal const string RegUninstallersKeyDirect =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
    internal const string RegUninstallersKeyWow =
        @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall";

    private readonly HashSet<Guid> _windowsInstallerValidGuids = new(windowsInstallerValidGuids);

    public AppSummary Parse(Registration key, string scope, string view)
    {
        var command = GetUninstallString(key);
        var name = key.GetStringSafe(RegistryNameDisplayName);
        var publisher = key.GetStringSafe(RegistryNamePublisher);
        if (name == null && publisher == null && command == null) return null;

        var guid = GetGuid(key);
        var verified = guid != Guid.Empty && _windowsInstallerValidGuids.Contains(guid);
        var kind = GetUninstallerType(key);
        if (verified && command == null) kind = "MSI";

        var warnings = new List<string>();
        var date = GetInstallDate(key);
        string bytes = null;
        if (key.GetValue(RegistryNameEstimatedSize, null) is { } size)
        {
            if (long.TryParse(size.ToString(), out var kb) && kb >= 0 && kb <= long.MaxValue / 1024)
                bytes = (kb * 1024).ToString(CultureInfo.InvariantCulture);
            else warnings.Add("SizeInvalid");
        }
        string path = key.GetStringSafe(RegistryNameInstallLocation)?.Trim('"');
        if (path != null && !(path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == '\\'))
        {
            warnings.Add("PathHidden");
            path = null;
        }
        return new AppSummary(Protocol.Id(), name ?? key.GetKeyName(), publisher,
            CleanupDisplayVersion(key.GetStringSafe(RegistryNameDisplayVersion)),
            date == DateTime.MinValue ? null : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bytes, bytes == null ? "Unknown" : "Registry", path, "Registry", scope, view, kind,
            new Flags(GetProtectedFlag(key), Convert.ToInt32(key.GetValue(RegistryNameSystemComponent, 0)) != 0,
                GetIsUpdate(key), verified), warnings.ToArray());
    }

    private static Guid GetGuid(Registration uninstallerKey)
    {
        // Look for a GUID registry entry
        var tempGuidString = uninstallerKey.GetStringSafe(RegistryNameBundleProviderKey);

        if (GuidTools.GuidTryParse(tempGuidString, out var resultGuid))
            return resultGuid;

        if (GuidTools.TryExtractGuid(uninstallerKey.GetKeyName(), out resultGuid))
            return resultGuid;
        string uninstallString = GetUninstallString(uninstallerKey);
        // Look for a valid GUID in the path
        return GuidTools.TryExtractGuid(uninstallString, out resultGuid) ? resultGuid : Guid.Empty;
    }

    private static string GetUninstallString(Registration uninstallerKey)
    {
        return GetKeyFuzzy(uninstallerKey, RegistryNameUninstallString) ?? GetQuietUninstallString(uninstallerKey);
    }

    private static string GetQuietUninstallString(Registration uninstallerKey)
    {
        return GetKeyFuzzy(uninstallerKey, RegistryNameQuietUninstallString);
    }

    private static string GetKeyFuzzy(Registration uninstallerKey, string keyName)
    {
        var uninstallString = uninstallerKey.GetStringSafe(keyName);
        if (uninstallString == null)
        {
            // Handle hidden uninstall strings like UninstallString_hidden
            uninstallString = uninstallerKey.GetValueNames()
                .Where(x => x.StartsWith(keyName, StringComparison.OrdinalIgnoreCase))
                .Select(uninstallerKey.GetStringSafe)
                .FirstOrDefault(x => !string.IsNullOrEmpty(x));
        }

        return uninstallString;
    }

    private static DateTime GetInstallDate(Registration uninstallerKey)
    {
        var dateString = uninstallerKey.GetStringSafe(RegistryNameInstallDate);
        if (dateString != null && dateString.Length == 8)
        {
            try
            {
                // Likely to be in YYYYMMDD format
                return new DateTime(int.Parse(dateString.Substring(0, 4)),
                                int.Parse(dateString.Substring(4, 2)),
                                int.Parse(dateString.Substring(6, 2)));
            }
            catch (ArgumentOutOfRangeException)
            {
                try
                {
                    // YYYYDDMM format instead of standard YYYYMMDD?
                    return new DateTime(int.Parse(dateString.Substring(0, 4)),
                                        int.Parse(dateString.Substring(6, 2)),
                                        int.Parse(dateString.Substring(4, 2)));
                }
                catch (SystemException)
                {
                }
            }
            catch (FormatException)
            {
            }
            catch (ArgumentException)
            {
            }
        }

        return DateTime.MinValue;
    }

    private static bool GetIsUpdate(Registration uninstallerKey)
    {
        var parentKeyName = uninstallerKey.GetStringSafe("ParentKeyName");
        if (!string.IsNullOrEmpty(parentKeyName))
            return true;

        var releaseType = uninstallerKey.GetStringSafe("ReleaseType");
        if (!string.IsNullOrEmpty(releaseType) &&
            new[] { "Update", "Hotfix" }.Any(x => releaseType.Contains(x, StringComparison.OrdinalIgnoreCase)))
            return true;

        var defaultValue = uninstallerKey.GetStringSafe(null);
        if (string.IsNullOrEmpty(defaultValue))
            return false;

        //Regex WindowsUpdateRegEx = new Regex(@"KB[0-9]{6}$"); //Doesnt work for all cases
        return defaultValue.Length > 6 && defaultValue.StartsWith("KB", StringComparison.Ordinal)
               && char.IsNumber(defaultValue[2]) && char.IsNumber(defaultValue.Last());
    }

    private static bool GetProtectedFlag(Registration uninstallerKey)
    {
        return Convert.ToInt32(uninstallerKey.GetValue("NoRemove", 0)) != 0;
    }

    private static string GetUninstallerType(Registration uninstallerKey)
    {
        // Detect MSI installer based on registry entry (the proper way)
        if (Convert.ToInt32(uninstallerKey.GetValue(RegistryNameWindowsInstaller, 0)) != 0)
        {
            return "MSI";
        }

        // Detect InnoSetup
        if (uninstallerKey.GetValueNames().Any(x => x.Contains("Inno Setup:")))
        {
            return "InnoSetup";
        }

        // Detect Steam
        if (uninstallerKey.GetKeyName().StartsWith("Steam App ", StringComparison.Ordinal))
        {
            return "Steam";
        }

        var uninstallString = GetUninstallString(uninstallerKey);

        return string.IsNullOrEmpty(uninstallString)
            ? "Unknown"
            : IdentifyCommand(uninstallString);
    }

    public static bool PathPointsToMsiExec(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        return new[] { "msiexec ", "msiexec.exe" }.Any(x => path.Contains(x, StringComparison.OrdinalIgnoreCase))
               || path.EndsWith(".msi", StringComparison.OrdinalIgnoreCase);
    }

    public static string CleanupDisplayVersion(string version)
    {
        return version?.Replace(", ", ".").Replace(". ", ".").Replace(",", ".").Replace(". ", ".").Trim();
    }

    private static string IdentifyCommand(string uninstallString)
    {
        // Detect MSI / Windows installer based on the uninstall string
        // e.g. "C:\ProgramData\Package Cache\{33d1fd90-4274-48a1-9bc1-97e33d9c2d6f}\vcredist_x86.exe"  /uninstall
        if (PathPointsToMsiExec(uninstallString) || new[] { @"\Package Cache\{", @"}\", ".exe" }.All(x => uninstallString.Contains(x, StringComparison.OrdinalIgnoreCase)))
            return "MSI";

        // Detect Sdbinst
        if (uninstallString.Contains("sdbinst", StringComparison.OrdinalIgnoreCase)
            && uninstallString.Contains(".sdb", StringComparison.OrdinalIgnoreCase))
            return "SdbInst";

        if (uninstallString.Contains(@"InstallShield Installation Information\{", StringComparison.OrdinalIgnoreCase))
            return "InstallShield";

        if (uninstallString.Contains("powershell.exe", StringComparison.OrdinalIgnoreCase) ||
            uninstallString.Contains(".ps1", StringComparison.OrdinalIgnoreCase))
            return "PowerShell";

        return "Win32";
    }
}

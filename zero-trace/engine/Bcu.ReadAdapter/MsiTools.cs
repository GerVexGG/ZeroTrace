/*
    Copyright (c) 2017 Marcin Szeniak (https://github.com/Klocman/)
    Apache License Version 2.0
    Изменено ZERO//TRACE. Выделены только правила чтения и распознавания.
    База и список изменений в docs/PATCHES.md.
*/
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Klocman.Tools;

namespace Bcu.ReadAdapter;

public static class MsiTools
{
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("msi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MsiEnumProductsW(int index, StringBuilder productCode);

    public static IEnumerable<Guid> MsiEnumProducts()
    {
        var sbProductCode = new StringBuilder(39);
        var iIdx = 0;

        int code;
        while ((code = MsiEnumProductsW(iIdx++, sbProductCode)) == 0)
        {
            var guidString = sbProductCode.ToString();
            if (GuidTools.GuidTryParse(guidString, out var guid))
                yield return guid;
            else
                throw new InvalidDataException("MSI GUID");
        }
        if (code != 259) throw new Win32Exception(code);
    }
}

/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Collection, Table, Asset & Color Attributes
 * Desc    : ListDrawerSettings, TableList, TableColumnWidth, HideInTables,
 *           AssetList, AssetSelector, ColorPalette
*************************************************************************************/

using System;
using System.Diagnostics;

namespace FH.Omi
{
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ListDrawerSettingsAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public bool ShowPaging = false;
        public int NumberOfItemsPerPage = 10;
        public bool HideAddButton = false;
        public bool HideRemoveButton = false;
        public bool Expanded = true;
        public bool ShowIndexLabels = false;
        public bool IsReadOnly = false;
        public string ListElementLabelName;
#else
        public bool ShowPaging { get => false; set { } }
        public int NumberOfItemsPerPage { get => 10; set { } }
        public bool HideAddButton { get => false; set { } }
        public bool HideRemoveButton { get => false; set { } }
        public bool Expanded { get => true; set { } }
        public bool ShowIndexLabels { get => false; set { } }
        public bool IsReadOnly { get => false; set { } }
        public string ListElementLabelName { get => null; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class TableListAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public bool ShowIndexLabels = false;
        public bool IsReadOnly = false;
        public bool Expanded = true;
        public bool ShowPaging = false;
        public int NumberOfItemsPerPage = 10;
        public int MinScrollViewHeight = 0;
        public int MaxScrollViewHeight = 0;
#else
        public bool ShowIndexLabels { get => false; set { } }
        public bool IsReadOnly { get => false; set { } }
        public bool Expanded { get => true; set { } }
        public bool ShowPaging { get => false; set { } }
        public int NumberOfItemsPerPage { get => 10; set { } }
        public int MinScrollViewHeight { get => 0; set { } }
        public int MaxScrollViewHeight { get => 0; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class TableColumnWidthAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly int Width;
        public readonly bool Resizable;
#endif

        public TableColumnWidthAttribute(int width, bool resizable = true)
        {
#if UNITY_EDITOR
            Width = width;
            Resizable = resizable;
#endif
        }
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class HideInTablesAttribute : BaseAttribute
    {
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class AssetListAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public string Path;
        public string AssetNamePrefix;
        public bool AutoPopulate = false;
#else
        public string Path { get => null; set { } }
        public string AssetNamePrefix { get => null; set { } }
        public bool AutoPopulate { get => false; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class AssetSelectorAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public string Paths;
        public string Filter;
#else
        public string Paths { get => null; set { } }
        public string Filter { get => null; set { } }
#endif
    }

    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false)]
    public sealed class ColorPaletteAttribute : BaseAttribute
    {
#if UNITY_EDITOR
        public readonly string PaletteName;
        public bool ShowAlpha = true;
        public bool HDR = false;
#else
        public bool ShowAlpha { get => true; set { } }
        public bool HDR { get => false; set { } }
#endif

        public ColorPaletteAttribute(string paletteName = null)
        {
#if UNITY_EDITOR
            PaletteName = paletteName;
#endif
        }
    }
}

/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Attribute Overview Window
 * Desc    : Odin-style interactive showcase window for all Omi attributes
*************************************************************************************/

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FH.Omi.Editor.Demo
{
    public sealed class OmiAttributeOverviewWindow : OmiMenuEditorWindow
    {
        private sealed class DemoEntry
        {
            public string MenuPath;
            public string Description;
            public string CodeSnippet;
            public Func<ScriptableObject> Factory;
            public ScriptableObject Instance;
        }

        private readonly List<DemoEntry> _Entries = new List<DemoEntry>();
        private readonly Dictionary<string, DemoEntry> _EntryByPath = new Dictionary<string, DemoEntry>();
        private readonly List<UnityEngine.Object> _ExtraOwnedObjects = new List<UnityEngine.Object>();
        private bool _ShowCode = true;

        protected override float MenuWidth => 260f;

        [MenuItem("Tools/FancyHub/Omi/Attribute Overview")]
        public static void Open()
        {
            var window = GetWindow<OmiAttributeOverviewWindow>("Omi Attribute Overview");
            window.minSize = new Vector2(760f, 480f);
            window.Show();
        }

        private void OnDisable()
        {
            _CleanupInstances();
        }

        protected override OmiMenuTree BuildMenuTree()
        {
            _CleanupInstances();
            _Entries.Clear();
            _EntryByPath.Clear();

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Groups & Layout/Groups",
                Description = "Organize fields into boxes, foldouts, tabs, horizontal rows, titled sections, and toggleable groups.",
                Factory = () => _CreateTemp<OmiDemoGroups>(),
                CodeSnippet =
@"[BoxGroup(""Box Group"")]
public string playerName = ""Hero"";

[FoldoutGroup(""Foldout Group"", expanded: true)]
public float moveSpeed = 5.5f;

[TabGroup(""Tabs"", ""Stats"")]
public int attack = 42;

[HorizontalGroup(""Row"")]
public int minDamage = 10;

[TitleGroup(""Title Group"", ""Optional subtitle"")]
public string description;

[ToggleGroup(""enableAudio"", ""Toggle Group (Audio)"")]
public float volume = 0.8f;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Groups & Layout/Order, Space & Indent",
                Description = "Control member draw order, vertical spacing, and indentation level.",
                Factory = () => _CreateTemp<OmiDemoOrderingAndSpacing>(),
                CodeSnippet =
@"[PropertyOrder(2)]
public string secondField;

[PropertyOrder(1)]
public string firstField;

[PropertyOrder(3)]
[PropertySpace(12f, 8f)]
[Indent(1)]
public string spacedAndIndented;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Visibility & State/Conditions & ReadOnly",
                Description = "Dynamically show, hide, enable, or disable members based on fields, properties, or methods, and expose non-serialized members.",
                Factory = () => _CreateTemp<OmiDemoConditions>(),
                CodeSnippet =
@"[ShowIf(""showAdvanced"")]
public float critChance = 0.25f;

[ShowIf(""weaponType"", DemoWeaponType.Bow)]
public int arrowCount = 30;

[EnableIf(""showAdvanced"")]
public float critMultiplier = 2.0f;

[ReadOnly]
public string readOnlyField;

[ShowInInspector]
public string ComputedProperty => ...;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Display & Controls/Labels, InfoBoxes & Color",
                Description = "Customize labels, suffixes, titles, expandable info boxes, and static or dynamic GUI colors.",
                Factory = () => _CreateTemp<OmiDemoLabelsAndBoxes>(),
                CodeSnippet =
@"[Title(""Custom Labels & Info Boxes"")]
[LabelText(""Custom Display Name"")]
public string renamedField;

[SuffixLabel(""ms"", overlay: true)]
public float latency = 16.6f;

[InfoBox(""Standard InfoBox message."", InfoMessageType.Info)]
public int infoTarget;

[GUIColor(0.4f, 0.9f, 0.6f)]
public string coloredField;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Display & Controls/Bars, Sliders & Pickers",
                Description = "Rich interactive controls for numeric bars, min-max ranges, enum toolbars, dropdown lists, asset previews, inline editors, and file/folder pickers.",
                Factory = () =>
                {
                    var demo = _CreateTemp<OmiDemoControls>();
                    var inline = _CreateTemp<OmiDemoInlineAsset>();
                    _ExtraOwnedObjects.Add(inline);
                    demo.inlineConfig = inline;
                    return demo;
                },
                CodeSnippet =
@"[ProgressBar(0, 100, 0.2f, 0.7f, 0.3f)]
public float health = 72f;

[MinMaxSlider(0f, 100f, showFields: true)]
public Vector2 spawnRange = new Vector2(20f, 75f);

[EnumToggleButtons]
public DemoWeaponType weapon;

[ValueDropdown(""GetQualityOptions"")]
public string quality = ""High"";

[InlineEditor(expanded: true)]
public OmiDemoInlineAsset inlineConfig;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Validation & Callbacks/Validation & Callbacks",
                Description = "Validate values inline, clamp numbers, react to Inspector edits, and inject custom IMGUI blocks.",
                Factory = () => _CreateTemp<OmiDemoValidationAndCallbacks>(),
                CodeSnippet =
@"[Required(""Please assign a target name."")]
public string requiredName;

[ValidateInput(""IsPositive"", ""Value must be greater than 0."")]
public int positiveNumber = -5;

[MinValue(0), MaxValue(100)]
public float clampedPercent = 50f;

[OnValueChanged(""OnValueUpdated"")]
public int watchedValue = 10;

[OnInspectorGUI]
private void DrawCustomSection() { ... }",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Buttons/Button Showcase",
                Description = "Turn methods into Inspector buttons, including custom heights, colors, and foldable parameter inputs.",
                Factory = () => _CreateTemp<OmiDemoButtons>(),
                CodeSnippet =
@"[Button]
private void DefaultButton() { ... }

[Button(""Large Green Button"", ButtonSizes.Large)]
[GUIColor(0.4f, 0.9f, 0.5f)]
private void LargeColoredButton() { ... }

[Button(""Spawn With Parameters"", ButtonSizes.Medium)]
private void SpawnWithParameters(string unitName = ""Goblin"", int count = 3, bool elite = false) { ... }",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Advanced/InlineButton, Range, Paging & Wrap",
                Description = "InlineButton, dynamic PropertyRange, DisplayAsString, ToggleLeft, EnumPaging, DelayedProperty, Wrap, InlineProperty, and ShowIfGroup.",
                Factory = () => _CreateTemp<OmiDemoAdvancedFields>(),
                CodeSnippet =
@"[InlineButton(""RandomizeSeed"", ""Random"")]
public int seed = 12345;

[PropertyRange(0, ""dynamicMax"")]
public float rangedValue = 80f;

[ToggleLeft]
public bool leftToggle = true;

[EnumPaging]
public DemoWeaponType pagedWeapon;

[Wrap(0, 360)]
public float wrappedAngle = 45f;

[InlineProperty]
public DemoInlineStat inlineStat;",
            });

            _Entries.Add(new DemoEntry
            {
                MenuPath = "Collections & Assets/TableList, ListSettings, Asset & Color",
                Description = "TableList with column widths, searchable paged ListDrawerSettings, ColorPalette, AssetsOnly, AssetSelector, and AssetList.",
                Factory = () => _CreateTemp<OmiDemoCollectionsAndAssets>(),
                CodeSnippet =
@"[TableList(ShowIndexLabels = true)]
public List<DemoTableRow> inventoryTable;

[Searchable]
[ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 3)]
public List<string> searchableTags;

[ColorPalette]
public Color accentColor;

[AssetSelector]
public Material selectedMaterial;

[AssetList(Path = ""Assets"")]
public List<ScriptableObject> projectAssets;",
            });

            var tree = new OmiMenuTree();
            foreach (var entry in _Entries)
            {
                entry.Instance = entry.Factory();
                tree.Add(entry.MenuPath, entry.Instance);
                _EntryByPath[entry.MenuPath] = entry;
            }
            return tree;
        }

        private T _CreateTemp<T>() where T : ScriptableObject
        {
            var obj = CreateInstance<T>();
            obj.hideFlags = HideFlags.HideAndDontSave;
            return obj;
        }

        private void _CleanupInstances()
        {
            foreach (var entry in _Entries)
            {
                if (entry.Instance != null)
                {
                    DestroyImmediate(entry.Instance);
                    entry.Instance = null;
                }
            }

            foreach (var extra in _ExtraOwnedObjects)
            {
                if (extra != null)
                    DestroyImmediate(extra);
            }
            _ExtraOwnedObjects.Clear();
        }

        protected override void OnBeginDrawEditors()
        {
            if (SelectedItem != null && _EntryByPath.TryGetValue(SelectedItem.FullPath, out var entry) && !string.IsNullOrEmpty(entry.Description))
            {
                EditorGUILayout.LabelField(entry.Description, EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.Space(4f);
            }
        }

        protected override void OnEndDrawEditors()
        {
            if (SelectedItem != null && _EntryByPath.TryGetValue(SelectedItem.FullPath, out var entry) && !string.IsNullOrEmpty(entry.CodeSnippet))
            {
                EditorGUILayout.Space(8f);
                _ShowCode = EditorGUILayout.Foldout(_ShowCode, "Example Code", true, EditorStyles.foldoutHeader);
                if (_ShowCode)
                {
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        EditorGUILayout.SelectableLabel(entry.CodeSnippet, EditorStyles.wordWrappedLabel, GUILayout.MinHeight(140f));
                    }
                }
            }
        }
    }
}

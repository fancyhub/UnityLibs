/*************************************************************************************
 * Author  : cunyu.fan
 * Title   : Omi Demo Samples
 * Desc    : ScriptableObject samples for the Omi Attribute Overview Window
*************************************************************************************/

using System.Collections.Generic;
using UnityEngine;

namespace FH.Omi.Editor.Demo
{
    internal enum DemoWeaponType
    {
        Sword,
        Bow,
        Staff,
        Dagger,
    }

    internal class OmiDemoInlineAsset : ScriptableObject
    {
        public string displayName = "Inline Config";
        [ProgressBar(0, 100)]
        public float power = 65f;
        public Color tint = new Color(0.3f, 0.8f, 1f, 1f);
    }

    internal class OmiDemoGroups : ScriptableObject
    {
        [BoxGroup("Box Group")]
        public string playerName = "Hero";

        [BoxGroup("Box Group")]
        public int level = 12;

        [FoldoutGroup("Foldout Group", expanded: true)]
        public float moveSpeed = 5.5f;

        [FoldoutGroup("Foldout Group")]
        public float jumpForce = 8.0f;

        [TabGroup("Tabs", "Stats")]
        public int attack = 42;

        [TabGroup("Tabs", "Stats")]
        public int defense = 18;

        [TabGroup("Tabs", "Visuals")]
        public Color primaryColor = Color.cyan;

        [TabGroup("Tabs", "Visuals")]
        public bool castShadows = true;

        [HorizontalGroup("Row")]
        public int minDamage = 10;

        [HorizontalGroup("Row")]
        public int maxDamage = 25;

        [TitleGroup("Title Group", "Optional subtitle goes here")]
        public string description = "Grouped under a titled header.";

        [HideInInspector]
        public bool enableAudio = true;

        [ToggleGroup("enableAudio", "Toggle Group (Audio)")]
        public float volume = 0.8f;

        [ToggleGroup("enableAudio", "Toggle Group (Audio)")]
        public bool loop = true;
    }

    internal class OmiDemoOrderingAndSpacing : ScriptableObject
    {
        [PropertyOrder(2)]
        public string secondField = "Declared first, ordered 2";

        [PropertyOrder(1)]
        public string firstField = "Declared second, ordered 1";

        [PropertyOrder(3)]
        [PropertySpace(12f, 8f)]
        [Indent(1)]
        public string spacedAndIndented = "SpaceBefore=12, SpaceAfter=8, Indent=1";
    }

    internal class OmiDemoConditions : ScriptableObject
    {
        public bool showAdvanced = true;
        public DemoWeaponType weaponType = DemoWeaponType.Sword;

        [ShowIf("showAdvanced")]
        public float critChance = 0.25f;

        [HideIf("showAdvanced")]
        public string simpleHint = "Shown when showAdvanced is false";

        [ShowIf("weaponType", DemoWeaponType.Bow)]
        public int arrowCount = 30;

        [EnableIf("showAdvanced")]
        public float critMultiplier = 2.0f;

        [DisableIf("showAdvanced")]
        public string lockedWhenAdvanced = "Disabled when showAdvanced is true";

        [ReadOnly]
        public string readOnlyField = "Cannot edit in Inspector";

        [ShowInInspector]
        private int _runtimeCounter = 7;

        [ShowInInspector]
        public string ComputedProperty => $"{weaponType} (Counter: {_runtimeCounter})";

        [DisableInPlayMode]
        public string disableInPlayMode = "Disabled while playing";

        [HideInPlayMode]
        public string hideInPlayMode = "Hidden while playing";
    }

    internal class OmiDemoLabelsAndBoxes : ScriptableObject
    {
        [Title("Custom Labels & Info Boxes", "Visual hierarchy helpers")]
        [LabelText("Custom Display Name")]
        public string renamedField = "Hello Omi";

        [HideLabel]
        public string noLabelField = "Field with HideLabel";

        [LabelWidth(200f)]
        public int wideLabelField = 100;

        [SuffixLabel("ms", overlay: true)]
        public float latency = 16.6f;

        [SuffixLabel("units", overlay: false)]
        public float distance = 42f;

        [InfoBox("Standard InfoBox message.", InfoMessageType.Info)]
        [InfoBox("Warning InfoBox example.", InfoMessageType.Warning)]
        public int infoTarget = 1;

        [DetailedInfoBox("Click this box to toggle details...", "Here is the detailed explanation shown when expanded.", InfoMessageType.Info)]
        public int detailedTarget = 2;

        [GUIColor(0.4f, 0.9f, 0.6f)]
        public string coloredField = "Tinted green";

        [GUIColor("GetDynamicColor")]
        public float dynamicColorValue = 0.5f;

        private Color GetDynamicColor()
        {
            return dynamicColorValue >= 0.5f ? new Color(0.5f, 1f, 0.5f) : new Color(1f, 0.5f, 0.5f);
        }
    }

    internal class OmiDemoControls : ScriptableObject
    {
        [ProgressBar(0, 100, 0.2f, 0.7f, 0.3f)]
        public float health = 72f;

        [MinMaxSlider(0f, 100f, showFields: true)]
        public Vector2 spawnRange = new Vector2(20f, 75f);

        [EnumToggleButtons]
        public DemoWeaponType weapon = DemoWeaponType.Staff;

        [ValueDropdown("GetQualityOptions")]
        public string quality = "High";

        [PreviewField(64f, ObjectFieldAlignment.Left)]
        public Texture2D icon = null;

        [InlineEditor(expanded: true)]
        public OmiDemoInlineAsset inlineConfig = null;

        [FolderPath]
        public string folderPath = "Assets";

        [FilePath(Extensions = "cs")]
        public string scriptPath = "";

        [MultiLineProperty(4)]
        public string notes = "Multi-line text area\nLine 2\nLine 3";

        private List<string> GetQualityOptions()
        {
            return new List<string> { "Low", "Medium", "High", "Ultra" };
        }
    }

    internal class OmiDemoValidationAndCallbacks : ScriptableObject
    {
        [Required("Please assign a target name.")]
        public string requiredName = "";

        [ValidateInput("IsPositive", "Value must be greater than 0.")]
        public int positiveNumber = -5;

        [MinValue(0)]
        [MaxValue(100)]
        public float clampedPercent = 50f;

        [OnValueChanged("OnValueUpdated")]
        public int watchedValue = 10;

        [ReadOnly]
        public string lastCallbackLog = "Change watchedValue to trigger callback";

        private bool IsPositive(int value)
        {
            return value > 0;
        }

        private void OnValueUpdated(int newValue)
        {
            lastCallbackLog = $"OnValueChanged fired -> {newValue}";
        }

        [OnInspectorGUI]
        private void DrawCustomSection()
        {
            UnityEditor.EditorGUILayout.HelpBox("Drawn via [OnInspectorGUI] method.", UnityEditor.MessageType.None);
        }
    }

    internal class OmiDemoButtons : ScriptableObject
    {
        [ReadOnly]
        public string lastAction = "Click any button below";

        [Button]
        private void DefaultButton()
        {
            lastAction = "DefaultButton clicked";
        }

        [Button("Medium Custom Button", ButtonSizes.Medium)]
        private void CustomLabelButton()
        {
            lastAction = "Medium Custom Button clicked";
        }

        [Button("Large Green Button", ButtonSizes.Large)]
        [GUIColor(0.4f, 0.9f, 0.5f)]
        private void LargeColoredButton()
        {
            lastAction = "Large Green Button clicked";
        }

        [Button("Spawn With Parameters", ButtonSizes.Medium)]
        private void SpawnWithParameters(string unitName = "Goblin", int count = 3, bool elite = false)
        {
            lastAction = $"Spawned {count}x {unitName} (elite={elite})";
        }

        [ButtonGroup("Actions")]
        private void Save()
        {
            lastAction = "ButtonGroup -> Save";
        }

        [ButtonGroup("Actions")]
        private void Load()
        {
            lastAction = "ButtonGroup -> Load";
        }

        [ButtonGroup("Actions")]
        private void ResetAll()
        {
            lastAction = "ButtonGroup -> ResetAll";
        }
    }

    [System.Serializable]
    internal struct DemoInlineStat
    {
        public int hp;
        public int mp;
    }

    [System.Serializable]
    internal class DemoTableRow
    {
        [TableColumnWidth(110)]
        public string name = "Item";
        [TableColumnWidth(60)]
        public int count = 1;
        public bool equipped = false;
        [HideInTables]
        public string hiddenNote = "Not shown in table";
    }

    [TypeInfoBox("This demo uses [TypeInfoBox] and showcases advanced field & group attributes.")]
    internal class OmiDemoAdvancedFields : ScriptableObject
    {
        [InlineButton("RandomizeSeed", "Random")]
        public int seed = 12345;

        public float dynamicMax = 200f;

        [PropertyRange(0, "dynamicMax")]
        public float rangedValue = 80f;

        [DisplayAsString]
        public string statusText = "Displayed as plain text";

        [ToggleLeft]
        public bool leftToggle = true;

        [EnumPaging]
        public DemoWeaponType pagedWeapon = DemoWeaponType.Sword;

        [DelayedProperty]
        public string delayedInput = "Press Enter to apply";

        [Wrap(0, 360)]
        public float wrappedAngle = 45f;

        [InlineProperty]
        public DemoInlineStat inlineStat = new DemoInlineStat { hp = 100, mp = 50 };

        public bool showBonusGroup = true;

        [ShowIfGroup("showBonusGroup")]
        [BoxGroup("showBonusGroup/Bonus Settings")]
        public int bonusDamage = 15;

        private void RandomizeSeed()
        {
            seed = UnityEngine.Random.Range(1000, 99999);
        }
    }

    internal class OmiDemoCollectionsAndAssets : ScriptableObject
    {
        [TableList(ShowIndexLabels = true)]
        public List<DemoTableRow> inventoryTable = new List<DemoTableRow>
        {
            new DemoTableRow { name = "Potion", count = 5, equipped = true },
            new DemoTableRow { name = "Elixir", count = 2, equipped = false },
        };

        [Searchable]
        [ListDrawerSettings(ShowPaging = true, NumberOfItemsPerPage = 3, ShowIndexLabels = true)]
        public List<string> searchableTags = new List<string> { "Fire", "Ice", "Lightning", "Poison", "Holy" };

        [ColorPalette]
        public Color accentColor = new Color(0.13f, 0.59f, 0.95f, 1f);

        [AssetsOnly]
        public Texture2D assetOnlyTexture = null;

        [AssetSelector]
        public Material selectedMaterial = null;

        [AssetList(Path = "Assets")]
        public List<ScriptableObject> projectAssets = new List<ScriptableObject>();
    }
}

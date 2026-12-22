/*************************************************************************************
 * Author  : cunyu.fan
 * Time    : 2026/12/22
 * Title   : LocalPrefs
 * Desc    : Drop-in PlayerPrefs replacement with selectable backend & per-user keys
*************************************************************************************/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace FH
{
    public static class LocalPrefs
    {
        private const string UserKeyPrefixRoot = "__u_";

        private static readonly ILocalPrefsBackend _Backend;
        private static string _UserId = string.Empty;
        private static string _UserPrefix = string.Empty;

        static LocalPrefs()
        {
            bool useUnity = false;
            if (UnityEngine.Application.isEditor)
                useUnity = false;
            else if (UnityEngine.Application.isMobilePlatform)
                useUnity = true;
            else
                useUnity = false;

            if (useUnity)
                _Backend = new UnityPlayerPrefsBackend();
            else
                _Backend = new FileLocalPrefsBackend("UserData/SS/AA/a.json");
        }

        public static string UserId => _UserId;

        public static void SetUserId(string id)
        {
            _UserId = id ?? string.Empty;
            _UserPrefix = string.IsNullOrEmpty(_UserId) ? string.Empty : $"{UserKeyPrefixRoot}{_UserId}_";
        }

        private static string _MakeUserKey(string key)
        {
            if (string.IsNullOrEmpty(_UserPrefix))
                return key;
            return _UserPrefix + key;
        }

        // Standard PlayerPrefs-compatible API
        public static void SetInt(string key, int value) => _Backend.SetInt(key, value);
        public static int GetInt(string key, int defaultValue = 0) => _Backend.GetInt(key, defaultValue);

        public static void SetFloat(string key, float value) => _Backend.SetFloat(key, value);
        public static float GetFloat(string key, float defaultValue = 0f) => _Backend.GetFloat(key, defaultValue);

        public static void SetString(string key, string value) => _Backend.SetString(key, value);
        public static string GetString(string key, string defaultValue = "") => _Backend.GetString(key, defaultValue);

        public static void SetBool(string key, bool value) => _Backend.SetInt(key, value ? 1 : 0);
        public static bool GetBool(string key, bool defaultValue = false) => _Backend.GetInt(key, defaultValue ? 1 : 0) != 0;

        public static bool HasKey(string key) => _Backend.HasKey(key);
        public static void DeleteKey(string key) => _Backend.DeleteKey(key);
        public static void DeleteAll() => _Backend.DeleteAll();
        public static void Save() => _Backend.Save();

        // User-scoped API
        public static void SetUserInt(string key, int value) => SetInt(_MakeUserKey(key), value);
        public static int GetUserInt(string key, int defaultValue = 0) => GetInt(_MakeUserKey(key), defaultValue);

        public static void SetUserFloat(string key, float value) => SetFloat(_MakeUserKey(key), value);
        public static float GetUserFloat(string key, float defaultValue = 0f) => GetFloat(_MakeUserKey(key), defaultValue);

        public static void SetUserString(string key, string value) => SetString(_MakeUserKey(key), value);
        public static string GetUserString(string key, string defaultValue = "") => GetString(_MakeUserKey(key), defaultValue);

        public static void SetUserBool(string key, bool value) => SetBool(_MakeUserKey(key), value);
        public static bool GetUserBool(string key, bool defaultValue = false) => GetBool(_MakeUserKey(key), defaultValue);

        public static bool HasUserKey(string key) => HasKey(_MakeUserKey(key));
        public static void DeleteUserKey(string key) => DeleteKey(_MakeUserKey(key));

        public static void DeleteUserAll()
        {
            if (string.IsNullOrEmpty(_UserPrefix))
                return;
            _Backend.DeleteKeysWithPrefix(_UserPrefix);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void _RegisterAutoSave()
        {
            Application.quitting -= Save;
            Application.quitting += Save;
        }


        private interface ILocalPrefsBackend
        {
            void SetInt(string key, int value);
            int GetInt(string key, int defaultValue = 0);
            void SetFloat(string key, float value);
            float GetFloat(string key, float defaultValue = 0f);
            void SetString(string key, string value);
            string GetString(string key, string defaultValue = "");
            bool HasKey(string key);
            void DeleteKey(string key);
            void DeleteKeysWithPrefix(string prefix);
            void DeleteAll();
            void Save();
        }


        private sealed class UnityPlayerPrefsBackend : ILocalPrefsBackend
        {
            public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
            public int GetInt(string key, int defaultValue = 0) => PlayerPrefs.GetInt(key, defaultValue);

            public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
            public float GetFloat(string key, float defaultValue = 0f) => PlayerPrefs.GetFloat(key, defaultValue);

            public void SetString(string key, string value) => PlayerPrefs.SetString(key, value ?? string.Empty);
            public string GetString(string key, string defaultValue = "") => PlayerPrefs.GetString(key, defaultValue);

            public bool HasKey(string key) => PlayerPrefs.HasKey(key);
            public void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
            public void DeleteAll() => PlayerPrefs.DeleteAll();
            public void Save() => PlayerPrefs.Save();

            public void DeleteKeysWithPrefix(string prefix)
            {
                Debug.LogWarning("[LocalPrefs] DeleteUserAll is not supported by UnityPlayerPrefsBackend.");
            }
        }

        private sealed class FileLocalPrefsBackend : ILocalPrefsBackend
        {
            public const string DefaultStorageFilePath = "UserData/local_prefs.json";

            [Serializable]
            private struct Entry
            {
                public string key;
                public string value;
            }

            [Serializable]
            private class PrefsData
            {
                public List<Entry> entries = new List<Entry>();
            }

            private readonly Dictionary<string, string> _Data = new Dictionary<string, string>();
            private string _StoragePath;
            private bool _Loaded;
            private bool _Dirty;

            public FileLocalPrefsBackend(string storage_path)
            {
                if (string.IsNullOrEmpty(storage_path))
                    storage_path = DefaultStorageFilePath;
                _StoragePath = Path.GetFullPath(storage_path);                
            }

            public void SetInt(string key, int value)
            {
                if (string.IsNullOrEmpty(key)) return;
                _EnsureLoaded();
                _Data[key] = value.ToString(CultureInfo.InvariantCulture);
                _Dirty = true;
            }

            public int GetInt(string key, int defaultValue = 0)
            {
                if (string.IsNullOrEmpty(key)) return defaultValue;
                _EnsureLoaded();
                if (_Data.TryGetValue(key, out string raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
                    return val;
                return defaultValue;
            }

            public void SetFloat(string key, float value)
            {
                if (string.IsNullOrEmpty(key)) return;
                _EnsureLoaded();
                _Data[key] = value.ToString("R", CultureInfo.InvariantCulture);
                _Dirty = true;
            }

            public float GetFloat(string key, float defaultValue = 0f)
            {
                if (string.IsNullOrEmpty(key)) return defaultValue;
                _EnsureLoaded();
                if (_Data.TryGetValue(key, out string raw) && float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out float val))
                    return val;
                return defaultValue;
            }

            public void SetString(string key, string value)
            {
                if (string.IsNullOrEmpty(key)) return;
                _EnsureLoaded();
                _Data[key] = value ?? string.Empty;
                _Dirty = true;
            }

            public string GetString(string key, string defaultValue = "")
            {
                if (string.IsNullOrEmpty(key)) return defaultValue;
                _EnsureLoaded();
                return _Data.TryGetValue(key, out string val) ? val : defaultValue;
            }

            public bool HasKey(string key)
            {
                if (string.IsNullOrEmpty(key)) return false;
                _EnsureLoaded();
                return _Data.ContainsKey(key);
            }

            public void DeleteKey(string key)
            {
                if (string.IsNullOrEmpty(key)) return;
                _EnsureLoaded();
                if (_Data.Remove(key))
                    _Dirty = true;
            }

            public void DeleteKeysWithPrefix(string prefix)
            {
                if (string.IsNullOrEmpty(prefix))
                    return;
                _EnsureLoaded();
                var keysToRemove = new List<string>();
                foreach (var k in _Data.Keys)
                {
                    if (k.StartsWith(prefix, StringComparison.Ordinal))
                        keysToRemove.Add(k);
                }
                foreach (var k in keysToRemove)
                    _Data.Remove(k);
                if (keysToRemove.Count > 0)
                    _Dirty = true;
            }

            public void DeleteAll()
            {
                _EnsureLoaded();
                if (_Data.Count > 0)
                {
                    _Data.Clear();
                    _Dirty = true;
                }
            }

            public void Save()
            {
                if (!_Loaded || !_Dirty)
                    return;
                _SaveInternal();
            }

            private void _EnsureLoaded()
            {
                if (_Loaded)
                    return;
                _Loaded = true;
                _Data.Clear();

                string path = _StoragePath;
                if (!File.Exists(path))
                    return;

                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    if (string.IsNullOrEmpty(json))
                        return;

                    var prefs = JsonUtility.FromJson<PrefsData>(json);
                    if (prefs?.entries != null)
                    {
                        for (int i = 0; i < prefs.entries.Count; i++)
                        {
                            var entry = prefs.entries[i];
                            if (!string.IsNullOrEmpty(entry.key))
                                _Data[entry.key] = entry.value ?? string.Empty;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LocalPrefs] Failed to load '{path}': {ex.Message}");
                }
            }

            private void _SaveInternal()
            {
                string path = _StoragePath;
                try
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    var prefs = new PrefsData();
                    foreach (var kv in _Data)
                    {
                        prefs.entries.Add(new Entry
                        {
                            key = kv.Key,
                            value = kv.Value ?? string.Empty,
                        });
                    }

                    string json = JsonUtility.ToJson(prefs, true);
                    string tmpPath = path + ".tmp";
                    File.WriteAllText(tmpPath, json, Encoding.UTF8);

                    if (File.Exists(path))
                        File.Delete(path);
                    File.Move(tmpPath, path);
                    _Dirty = false;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LocalPrefs] Failed to save '{path}': {ex.Message}");
                }
            }
        }
    }

}

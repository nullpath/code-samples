using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ConfigInjector
{
#if UNITY_EDITOR
    class ConfigInjectorInitializer : UnityEditor.AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            if (deletedAssets.Length > 0)
                ConfigInjectorFile.ValidateConfig();

            // Auto-sync watched folders when folders are created/moved/deleted
            bool foldersChanged = importedAssets.Any(p => UnityEditor.AssetDatabase.IsValidFolder(p))
                                  || movedAssets.Any(p => UnityEditor.AssetDatabase.IsValidFolder(p))
                                  || deletedAssets.Length > 0;

            if (!foldersChanged) return;

            ConfigInjectorData data = ConfigInjectorFile.LoadConfigEditor();
            if (data != null)
            {
                ConfigInjectorFile.CleanInvalidWatchedFolders(data);
                ConfigInjectorFile.CleanInvalidFolders(data);
                ConfigInjectorFile.SyncWatchedFolders(data);
            }
        }
    }
#endif

    static class ConfigInjector
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Inject()
        {
            ConfigInjectorData data = ConfigInjectorFile.LoadConfig();
            if (data == null)
            {
                Debug.LogError("[ConfigInjector] ConfigInjectorData not found.");
                return;
            }

            List<ScriptableObject> allConfigs = CollectScriptableObjects(data);
            if (allConfigs.Count == 0) return;

            HashSet<Assembly> requiredAssemblies = ResolveAssemblies(allConfigs);
            InjectConfigs(allConfigs, requiredAssemblies, data.ShowLogs);
        }

        /// <summary>
        /// Collects all ScriptableObjects from configured search folders
        /// </summary>
        static List<ScriptableObject> CollectScriptableObjects(ConfigInjectorData data)
        {
            List<ScriptableObject> result = new();

            foreach (FolderSearchEntry entry in data.SearchFolders)
            {
                if (string.IsNullOrEmpty(entry.FolderPath)) continue;

                string resourcePath = ConvertToResourcePath(entry.FolderPath);
                if (resourcePath == null) continue;

                Object[] loaded = Resources.LoadAll(resourcePath);

                foreach (Object obj in loaded)
                {
                    if (obj is ScriptableObject so && so is not ConfigInjectorData)
                        result.Add(so);
                }
            }

            return result;
        }

        /// <summary>
        /// Resolves assemblies that need to be scanned based on found ScriptableObjects
        /// </summary>
        static HashSet<Assembly> ResolveAssemblies(List<ScriptableObject> configs)
        {
            HashSet<Assembly> assemblies = new();
            foreach (ScriptableObject config in configs)
            {
                Assembly assembly = config.GetType().Assembly;
                assemblies.Add(assembly);
            }

            return assemblies;
        }

        /// <summary>
        /// Injects ScriptableObjects into static readonly fields across resolved assemblies
        /// </summary>
        static void InjectConfigs(List<ScriptableObject> configs, HashSet<Assembly> assemblies, bool showLogs)
        {
            foreach (Assembly assembly in assemblies)
            {
                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException e)
                {
                    types = e.Types.Where(t => t != null).ToArray();
                }

                foreach (Type type in types)
                {
                    FieldInfo[] fields = type
                        .GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                        .Where(f => f.IsStatic && f.IsInitOnly)
                        .Where(f => f.FieldType.Inherits(typeof(ScriptableObject)))
                        .ToArray();

                    foreach (FieldInfo field in fields)
                    {
                        foreach (ScriptableObject config in configs)
                        {
                            if (config.GetType() != field.FieldType) continue;

                            field.SetValue(null, config);

                            if (showLogs)
                                Debug.Log($"[ConfigInjector] Injected {config.name} → {type.Name}.{field.Name}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Converts an asset path to a Resources-relative path
        /// </summary>
        static string ConvertToResourcePath(string assetPath)
        {
            const string resourcesFolder = "Resources";
            string[] segments = assetPath.Replace('\\', '/').TrimEnd('/').Split('/');

            int index = Array.LastIndexOf(segments, resourcesFolder);
            if (index < 0) return null;

            return string.Join("/", segments, index + 1, segments.Length - index - 1);
        }
    }
}
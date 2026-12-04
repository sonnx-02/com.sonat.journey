#if SONAT_ADDRESSABLES
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Sonat.Journey.Editor
{
    /// <summary>
    /// The package ships a read-only <c>Journey</c> Addressables group with every base view. Registering adds that group
    /// to the project's settings. A game that re-skins a view copies the entries into its own
    /// <see cref="ProjectGroupName"/> group instead, where an address can point at a prefab variant.
    /// </summary>
    public static class JourneyAddressablesSetup
    {
        public const string PackageRoot = "Packages/com.sonat.journey/Runtime.UI/Assets";
        public const string PackageGroupPath = PackageRoot + "/Journey.asset";
        public const string SchemaFolder = PackageRoot + "/Schemas";
        public const string ProjectGroupName = "Journey Overrides";
        private const string LogPrefix = "[Sonat.Journey]";

        public static AddressableAssetGroup PackageGroup => AssetDatabase.LoadAssetAtPath<AddressableAssetGroup>(PackageGroupPath);

        [MenuItem("Sonat/Journey/Register Addressables")]
        public static void Register()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var package = PackageGroup;
            if (package == null)
            {
                Debug.LogError($"{LogPrefix} Package group not found at {PackageGroupPath}.");
                return;
            }

            if (!settings.groups.Contains(package))
            {
                var existing = ExistingAddresses(settings);
                if (package.entries.Any(e => existing.Contains(e.address) || settings.FindAssetEntry(e.guid) != null))
                {
                    int copied = CopyMissing(settings, package);
                    Debug.Log($"{LogPrefix} The project already registers journey views, so the package group was not " +
                              $"added; copied {copied} missing entries into '{ProjectGroupName}'.");
                }
                else
                {
                    settings.groups.Add(package);
                    settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupAdded, package, true, true);
                    Debug.Log($"{LogPrefix} Added the package group '{package.Name}' to the Addressables settings.");
                }
            }

            Save(settings);
        }

        /// <summary>
        /// Takes the package group out of the settings and registers its missing entries in <see cref="ProjectGroupName"/>,
        /// where an address can be pointed at a prefab variant.
        /// </summary>
        [MenuItem("Sonat/Journey/Copy Group To Project")]
        public static void CopyGroupToProject()
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var package = PackageGroup;
            if (package == null)
            {
                Debug.LogError($"{LogPrefix} Package group not found at {PackageGroupPath}.");
                return;
            }

            if (settings.groups.Remove(package))
                settings.SetDirty(AddressableAssetSettings.ModificationEvent.GroupRemoved, package, true, true);
            int copied = CopyMissing(settings, package);
            Save(settings);
            Debug.Log($"{LogPrefix} Copied {copied} entries into '{ProjectGroupName}'.");
        }

        /// <summary>
        /// Package authoring: the package group with <paramref name="entries"/> (prefab guid, address), created in the
        /// package on first use and kept read-only.
        /// </summary>
        internal static void WritePackageGroup(IEnumerable<(string guid, string address)> entries)
        {
            var settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            var group = PackageGroup ?? CreatePackageGroup(settings);
            if (group == null) return;

            SetReadOnly(group, false);
            foreach (var (guid, address) in entries)
            {
                var entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.SetAddress(address, false);
            }

            SetReadOnly(group, true);
            EditorUtility.SetDirty(group);
            Save(settings);
        }

        private static AddressableAssetGroup CreatePackageGroup(AddressableAssetSettings settings)
        {
            var group = settings.CreateGroup("Journey", false, false, false, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            if (!AssetDatabase.IsValidFolder(SchemaFolder))
                AssetDatabase.CreateFolder(PackageRoot, "Schemas");

            foreach (var schema in group.Schemas)
            {
                var from = AssetDatabase.GetAssetPath(schema);
                var to = $"{SchemaFolder}/Journey_{schema.GetType().Name}.asset";
                var error = AssetDatabase.MoveAsset(from, to);
                if (!string.IsNullOrEmpty(error)) Debug.LogError($"{LogPrefix} Could not move {from}: {error}");
            }

            var moveError = AssetDatabase.MoveAsset(AssetDatabase.GetAssetPath(group), PackageGroupPath);
            if (!string.IsNullOrEmpty(moveError))
            {
                Debug.LogError($"{LogPrefix} Could not move the group into the package: {moveError}");
                return null;
            }

            return PackageGroup;
        }

        private static void SetReadOnly(AddressableAssetGroup group, bool readOnly)
        {
            var serialized = new SerializedObject(group);
            serialized.FindProperty("m_ReadOnly").boolValue = readOnly;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static int CopyMissing(AddressableAssetSettings settings, AddressableAssetGroup package)
        {
            var existing = ExistingAddresses(settings);
            AddressableAssetGroup group = null;
            int added = 0;
            foreach (var e in package.entries.ToList())
            {
                if (existing.Contains(e.address)) continue;
                group ??= settings.FindGroup(ProjectGroupName) ??
                          settings.CreateGroup(ProjectGroupName, false, false, false, null,
                              typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                settings.CreateOrMoveEntry(e.guid, group, false, false).SetAddress(e.address, false);
                added++;
            }

            return added;
        }

        private static HashSet<string> ExistingAddresses(AddressableAssetSettings settings) =>
            new HashSet<string>(settings.groups.Where(g => g != null).SelectMany(g => g.entries).Select(e => e.address));

        private static void Save(AddressableAssetSettings settings)
        {
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif

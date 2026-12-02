#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace Vtcong.Bootstrap
{
    // bản sao giống hệt nằm trong Bootstrap của mọi package com.vtcong.*; chỉ bản có tên assembly nhỏ nhất chạy
    // package.json không khai báo được git URL trong "dependencies", nên mỗi package ghi phụ thuộc vào "vtcongDependencies"
    // assembly này không tham chiếu assembly nào khác, để vẫn biên dịch được khi đang thiếu phụ thuộc
    [InitializeOnLoad]
    internal static class VtcongDependencyInstaller
    {
        private const string Title = "VTC Packages";
        private const string Prefix = "com.vtcong.";
        private const string CheckedKey = "vtcong.deps.checked";
        private const string TriedKeyPrefix = "vtcong.deps.tried.";

        [Serializable]
        private class Dependency
        {
            public string name;
            public string url;
            public string assembly;
        }

        [Serializable]
        private class Manifest
        {
            public Dependency[] vtcongDependencies;
        }

        private static ListRequest _list;
        private static AddAndRemoveRequest _add;

        static VtcongDependencyInstaller()
        {
            EditorApplication.delayCall += Begin;
        }

        private static void Begin()
        {
            if (SessionState.GetBool(CheckedKey, false) || !IsLeader()) return;
            _list = Client.List(true, false);
            EditorApplication.update += PollList;
        }

        private static bool IsLeader()
        {
            var self = typeof(VtcongDependencyInstaller).Assembly.GetName().Name;
            var leader = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetType(typeof(VtcongDependencyInstaller).FullName, false) != null)
                .Select(a => a.GetName().Name)
                .OrderBy(n => n, StringComparer.Ordinal)
                .FirstOrDefault();
            return leader == null || leader == self;
        }

        private static void PollList()
        {
            if (_list == null || !_list.IsCompleted) return;
            EditorApplication.update -= PollList;
            var installed = _list.Status == StatusCode.Success ? _list.Result.ToArray() : Array.Empty<UnityEditor.PackageManager.PackageInfo>();
            _list = null;

            var names = new HashSet<string>(installed.Select(p => p.name));
            var assemblies = new HashSet<string>(AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name));
            var missing = new Dictionary<string, Dependency>();
            foreach (var package in installed)
            {
                if (!package.name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                foreach (var dependency in ReadDependencies(package))
                {
                    if (string.IsNullOrEmpty(dependency.name) || string.IsNullOrEmpty(dependency.url)) continue;
                    if (names.Contains(dependency.name) || assemblies.Contains(dependency.assembly)) continue;
                    if (SessionState.GetBool(TriedKeyPrefix + dependency.name, false)) continue;
                    missing[dependency.name] = dependency;
                }
            }

            // chưa đặt CheckedKey khi còn cài: sau lần reload do cài xong sẽ quét lại để bắt phụ thuộc bắc cầu
            if (missing.Count == 0)
            {
                SessionState.SetBool(CheckedKey, true);
                return;
            }

            foreach (var name in missing.Keys) SessionState.SetBool(TriedKeyPrefix + name, true);
            var urls = missing.Values.Select(d => d.url).ToArray();
            Debug.Log($"[{Title}] Thiếu package phụ thuộc, đang cài:\n{string.Join("\n", urls)}");
            _add = Client.AddAndRemove(urls);
            EditorApplication.update += PollAdd;
        }

        private static IEnumerable<Dependency> ReadDependencies(UnityEditor.PackageManager.PackageInfo package)
        {
            try
            {
                var json = File.ReadAllText(Path.Combine(package.resolvedPath, "package.json"));
                return JsonUtility.FromJson<Manifest>(json)?.vtcongDependencies ?? Array.Empty<Dependency>();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[{Title}] Không đọc được package.json của {package.name}: {e.Message}");
                return Array.Empty<Dependency>();
            }
        }

        private static void PollAdd()
        {
            if (_add == null || !_add.IsCompleted) return;
            EditorApplication.update -= PollAdd;

            if (_add.Status == StatusCode.Success)
                Debug.Log($"[{Title}] Đã cài package phụ thuộc.");
            else
                Debug.LogError($"[{Title}] Không cài được package phụ thuộc: {_add.Error?.message}\n" +
                               "Cài thủ công: Window > Package Manager > + > Add package from git URL.");

            _add = null;
        }
    }
}
#endif

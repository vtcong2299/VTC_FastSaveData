#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.Networking;

namespace Vtcong.Bootstrap
{
    // bản sao giống hệt nằm trong Bootstrap của mọi package com.vtcong.*; mỗi phiên editor chỉ một bản chạy
    [InitializeOnLoad]
    internal static class VtcongPackageUpdater
    {
        private const string Prefix = "com.vtcong.";
        private const string SessionKey = "vtcong.updater.checked";
        private const string SkipKeyPrefix = "vtcong.updater.skip.";
        private const string Title = "VTC Packages";

        // bản thấp hơn baseline được tự nâng lên bản mới nhất; bản từ baseline trở lên chỉ hỏi người dùng
        // luôn cài bằng git URL không gắn tag: gắn tag thì nút Update của Package Manager chỉ tải lại đúng tag đó
        private static readonly Dictionary<string, string> Baselines = new()
        {
            { "com.vtcong.singleton", "1.1.0" },
            { "com.vtcong.core", "1.1.0" },
            { "com.vtcong.custombehaviour", "1.1.0" },
            { "com.vtcong.fastpool", "1.1.0" },
            { "com.vtcong.fastsave", "1.1.0" },
        };

        private static ListRequest _list;
        private static readonly List<(string Id, string Url, Version Installed, UnityWebRequest Request)> Checks = new();

        static VtcongPackageUpdater()
        {
            EditorApplication.delayCall += Begin;
        }

        private static void Begin()
        {
            if (Application.isBatchMode || SessionState.GetBool(SessionKey, false)) return;
            SessionState.SetBool(SessionKey, true);

            _list = Client.List(true, false);
            EditorApplication.update += PollList;
        }

        private static void PollList()
        {
            if (_list == null || !_list.IsCompleted) return;
            EditorApplication.update -= PollList;
            var result = _list.Status == StatusCode.Success ? _list.Result.ToArray() : Array.Empty<UnityEditor.PackageManager.PackageInfo>();
            _list = null;

            var lift = new List<string>();
            foreach (var info in result)
            {
                if (info.source != PackageSource.Git || !info.name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                if (!TryParse(info.version, out var installed) || !TryGitHub(info.packageId, out var url, out var raw)) continue;

                if (Baselines.TryGetValue(info.name, out var baseline) && installed < Version.Parse(baseline))
                {
                    lift.Add(url);
                    continue;
                }

                // query string để không nhận bản package.json cũ còn nằm trong cache của raw.githubusercontent
                var request = UnityWebRequest.Get($"{raw}/HEAD/package.json?t={DateTime.UtcNow.Ticks}");
                request.timeout = 10;
                request.SendWebRequest();
                Checks.Add((info.name, url, installed, request));
            }

            if (lift.Count > 0)
            {
                foreach (var check in Checks) check.Request.Dispose();
                Checks.Clear();
                Debug.Log($"[{Title}] Bản thấp hơn bản tối thiểu, nâng lên bản mới nhất:{string.Join(", ", lift)}");
                Client.AddAndRemove(lift.ToArray());
                return;
            }

            if (Checks.Count > 0) EditorApplication.update += PollRemote;
        }

        private static void PollRemote()
        {
            if (Checks.Any(c => !c.Request.isDone)) return;
            EditorApplication.update -= PollRemote;

            var updates = new List<(string Id, string Url, Version Installed, Version Latest)>();
            foreach (var check in Checks)
            {
                if (check.Request.result == UnityWebRequest.Result.Success
                    && TryParse(Regex.Match(check.Request.downloadHandler.text, "\"version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value, out var latest)
                    && latest > check.Installed
                    && EditorPrefs.GetString(SkipKeyPrefix + check.Id) != latest.ToString())
                    updates.Add((check.Id, check.Url, check.Installed, latest));
                check.Request.Dispose();
            }
            Checks.Clear();

            if (updates.Count == 0) return;

            var lines = string.Join("\n", updates.Select(u => $"{u.Id}: {u.Installed} -> {u.Latest}"));
            var choice = EditorUtility.DisplayDialogComplex(Title, $"Có bản mới cho package:\n\n{lines}", "Cập nhật", "Để sau", "Bỏ qua bản này");
            if (choice == 0)
            {
                Debug.Log($"[{Title}] Đang cập nhật:\n{lines}");
                Client.AddAndRemove(updates.Select(u => u.Url).ToArray());
            }
            else if (choice == 2)
                foreach (var update in updates)
                    EditorPrefs.SetString(SkipKeyPrefix + update.Id, update.Latest.ToString());
        }

        // packageId của package git có dạng "<tên>@<git url>[#tag]"; trả về git URL đã bỏ tag và gốc raw.githubusercontent
        private static bool TryGitHub(string packageId, out string url, out string raw)
        {
            var match = Regex.Match(packageId ?? string.Empty, @"@(?:git\+)?https://github\.com/([^/]+)/([^/#?]+?)(?:\.git)?(?:[#?].*)?$");
            url = match.Success ? $"https://github.com/{match.Groups[1].Value}/{match.Groups[2].Value}.git" : null;
            raw = match.Success ? $"https://raw.githubusercontent.com/{match.Groups[1].Value}/{match.Groups[2].Value}" : null;
            return match.Success;
        }

        private static bool TryParse(string version, out Version parsed) =>
            Version.TryParse((version ?? string.Empty).Split('-', '+')[0], out parsed);
    }
}
#endif

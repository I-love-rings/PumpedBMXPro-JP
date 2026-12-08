// PumpedBMXJP.cs — Pumped BMX Pro 日本語化パッチ（BepInEx 5 プラグイン）
//
// ゲームの文字列は sharedassets0.assets 内の XML（<text key="..." en="..." fr="..." .../>）にあり、
// Curve.Localisation.Localiser が「言語コード」の属性を読み込んで使います。
// 言語コード "ja"（eLanguage.Japanese）の枠はゲームのコードに最初からあるので、このプラグインは
// ゲームのファイルを書き換えずに次のことを行います。
//   1. 使える言語に日本語を追加する（Localiser.SetAllowedLanguages）
//   2. 日本語のときは英語の文字列を読み込んだうえで、translation_ja.tsv の訳で上書きする
//      （訳の無いキーは英語のまま表示される）
//   3. 既定では常に日本語で表示する（PC 版には言語を選ぶ画面が無いため）。
//      設定 AlwaysJapanese = false にすると英語などゲーム本来の言語に戻る。
//      （言語ボタンがある版のために、ボタンの English → … → Русский の次に「日本語」を加える処理も入れてある）
//   4. ゲームの TextMeshPro は旧版で動的フォント非対応のため、作成済みの SDF アトラス
//      （ZenMaruGothic-*.sdf.bytes）から TMP_FontAsset を組み立て、ゲームの全フォントのフォールバックに登録する
//   5. F10 で translation_ja.tsv を読み直す（訳文の確認用）
//   6. ゲーム側の不具合修正: タイトル画面右上のプレーヤー名が「WWWW…」のままになる問題
//      （Secur32.GetUserName が、Windows のユーザー名が 16 文字未満だと Substring(0,16) で例外になる）
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using Curve;
using Curve.Localisation;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace PumpedBMXJP
{
    [BepInPlugin(Guid, "Pumped BMX Pro JP", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "jp.ilovering.pumpedbmxjp";
        public const string Version = "1.0.0";
        public const string LangCode = "ja";
        public const string SaveKey = "currentLanguage";

        internal static ManualLogSource Log;
        internal static string Dir;
        internal static ConfigEntry<bool> AutoSelectOnJapaneseOS;
        internal static ConfigEntry<bool> AlwaysJapanese;
        internal static ConfigEntry<string> FontFile;
        internal static ConfigEntry<KeyCode> ReloadKey;

        void Awake()
        {
            Log = Logger;
            Dir = Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            AlwaysJapanese = Config.Bind("General", "AlwaysJapanese", true,
                "true: 常に日本語で表示する。false: ゲーム本来の言語（通常は英語）で表示する");
            AutoSelectOnJapaneseOS = Config.Bind("General", "AutoSelectOnJapaneseOS", true,
                "（言語ボタンがある版のみ）AlwaysJapanese = false のとき、初回起動時に Windows が日本語なら日本語にする");
            FontFile = Config.Bind("Font", "FontFile", "ZenMaruGothic-Bold.sdf.bytes",
                "日本語フォント（このプラグインのフォルダにある .sdf.bytes ファイル名）");
            ReloadKey = Config.Bind("Debug", "ReloadKey", KeyCode.F10,
                "translation_ja.tsv を読み直すキー（None で無効）");

            Translations.Load();
            try
            {
                var h = new Harmony(Guid);
                Patches.Apply(h);
                int n = 0;
                foreach (var m in h.GetPatchedMethods()) { n++; Log.LogDebug("patched: " + m.DeclaringType + "." + m.Name); }
                Log.LogInfo("パッチを適用しました（" + n + " 箇所）");
            }
            catch (Exception e)
            {
                Log.LogError("パッチの適用に失敗しました: " + e);
            }
            // BepInEx の管理オブジェクトはゲームに破棄されることがあるため、専用の GameObject で処理を回す
            var go = new GameObject("PumpedBMXJP_Runner");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        internal static bool IsJapaneseSelected()
        {
            if (AlwaysJapanese.Value) return true;
            try
            {
                var sgm = Game.GetSaveGameManager();
                return sgm != null && sgm.GetString(SaveKey, string.Empty) == LangCode;
            }
            catch { return false; }
        }
    }

    // ------------------------------------------------------------------ 訳文
    internal static class Translations
    {
        internal static Dictionary<string, string> Map = new Dictionary<string, string>();

        // 形式: キー<TAB>訳文。訳文中の改行は \n、タブは \t、バックスラッシュは \\ と書く。# で始まる行は注釈
        internal static void Load()
        {
            var map = new Dictionary<string, string>();
            string path = Path.Combine(Plugin.Dir, "translation_ja.tsv");
            try
            {
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (raw.Length == 0 || raw[0] == '#') continue;
                    int t = raw.IndexOf('\t');
                    if (t <= 0) continue;
                    string v = Unescape(raw.Substring(t + 1));
                    if (v.Length > 0) map[raw.Substring(0, t)] = v;
                }
                Map = map;
                Plugin.Log.LogInfo("訳文 " + map.Count + " 件を読み込みました");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("訳文ファイルを読み込めませんでした: " + path + " : " + e.Message);
            }
        }

        static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char d = s[++i];
                    if (d == 'n') sb.Append('\n');
                    else if (d == 't') sb.Append('\t');
                    else sb.Append(d);
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        internal static void Overlay(Dictionary<string, string> strings)
        {
            if (strings == null) return;
            foreach (var kv in Map) strings[kv.Key] = kv.Value;
        }
    }

    // ------------------------------------------------------------------ 常駐処理
    public class Runner : MonoBehaviour
    {
        float next;

        void Update()
        {
            if (Plugin.ReloadKey.Value != KeyCode.None && Input.GetKeyDown(Plugin.ReloadKey.Value))
            {
                Translations.Load();
                Patches.ReloadStrings();
            }
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;
            JpFont.RegisterFallbacks();
        }
    }

    // ------------------------------------------------------------------ Harmony
    internal static class Patches
    {
        // HarmonyX の PatchAll はメソッド単位の属性だけのクラスを拾わないことがあるため、個別に当てる
        internal static void Apply(Harmony h)
        {
            Patch(h, typeof(Localiser), "SetAllowedLanguages", null, "SetAllowedLanguages_Postfix");
            Patch(h, typeof(Localiser), "LoadStringsFromTextAsset", "LoadStringsFromTextAsset_Prefix", null);
            Patch(h, typeof(Localiser), "LoadStrings", null, "LoadStrings_Postfix");
            Patch(h, typeof(Localiser), "LoadLanguage", "LoadLanguage_Prefix", null);
            Patch(h, typeof(LanguageToggleController), "Start", "Toggle_Start_Prefix", null);
            Patch(h, typeof(LanguageToggleController), "OnClick", "Toggle_OnClick_Prefix", null);
            Patch(h, typeof(Curve.SaveGameSystem.SaveGameManager), "Load", null, "SaveLoad_Postfix");
            var gun = AccessTools.Method(typeof(Secur32), "GetUserName");
            if (gun != null)
                h.Patch(gun, finalizer: new HarmonyMethod(AccessTools.Method(typeof(Patches), "GetUserName_Finalizer")));
        }

        static void Patch(Harmony h, Type type, string method, string prefix, string postfix)
        {
            var original = AccessTools.Method(type, method);
            if (original == null) { Plugin.Log.LogError("メソッドが見つかりません: " + type + "." + method); return; }
            h.Patch(original,
                prefix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Patches), prefix)),
                postfix == null ? null : new HarmonyMethod(AccessTools.Method(typeof(Patches), postfix)));
        }

        static Localiser Loc()
        {
            try { return Game.GetLocaliser(); } catch { return null; }
        }

        internal static void SetJapanese()
        {
            var loc = Loc();
            if (loc == null) return;
            if (Localiser.GetLanguage() == eLanguage.Japanese) ReloadStrings();
            else loc.SetLanguage(eLanguage.Japanese);
        }

        internal static void ReloadStrings()
        {
            var loc = Loc();
            if (loc == null || Localiser.GetLanguage() != eLanguage.Japanese) return;
            Traverse.Create(loc).Method("LoadStrings", eLanguage.Japanese).GetValue();
        }

        // 1. 使える言語（"en fr es de ru"）に日本語を足す
        static void SetAllowedLanguages_Postfix(Localiser __instance)
        {
            var list = Traverse.Create(__instance).Field("_allowedLanguages").GetValue<List<eLanguage>>();
            if (list != null && !list.Contains(eLanguage.Japanese)) list.Add(eLanguage.Japanese);
        }

        // 常に日本語: 起動時（Localiser.Initialise）やゲームが言語を設定するときに、日本語へ差し替える
        static void LoadLanguage_Prefix(ref eLanguage __0)
        {
            if (Plugin.AlwaysJapanese.Value) __0 = eLanguage.Japanese;
        }

        // 2. XML に ja 属性は無いので、英語を読み込ませる（このあと LoadStrings_Postfix で訳を上書き）
        static void LoadStringsFromTextAsset_Prefix(ref string __1)
        {
            if (__1 == Plugin.LangCode) __1 = "en";
        }

        static void LoadStrings_Postfix(Localiser __instance, eLanguage __0)
        {
            if (__0 != eLanguage.Japanese) return;
            var strings = Traverse.Create(__instance).Field("_strings").GetValue<Dictionary<string, string>>();
            Translations.Overlay(strings);
            JpFont.RegisterFallbacks();
        }

        // 3. 言語ボタン: 保存されている言語の反映（日本語のとき・初回起動時）
        static bool Toggle_Start_Prefix()
        {
            try
            {
                var sgm = Game.GetSaveGameManager();
                if (sgm == null) return true;
                string cur = sgm.GetString(Plugin.SaveKey, string.Empty);
                bool first = !sgm.HasKey(Plugin.SaveKey) || cur == string.Empty;
                if (first && Plugin.AutoSelectOnJapaneseOS.Value && UnityEngine.Application.systemLanguage == SystemLanguage.Japanese)
                {
                    sgm.SetString(Plugin.SaveKey, Plugin.LangCode);
                    cur = Plugin.LangCode;
                }
                if (cur == Plugin.LangCode || Plugin.AlwaysJapanese.Value)
                {
                    SetJapanese();
                    return false;
                }
            }
            catch (Exception e) { Plugin.Log.LogError("言語の反映に失敗しました: " + e); }
            return true;
        }

        // 言語ボタンを押したとき: … → Русский → 日本語 → English → …
        static bool Toggle_OnClick_Prefix()
        {
            try
            {
                var sgm = Game.GetSaveGameManager();
                if (sgm == null) return true;
                string cur = sgm.GetString(Plugin.SaveKey, string.Empty);
                if (cur == "ru")
                {
                    sgm.SetString(Plugin.SaveKey, Plugin.LangCode);
                    SetJapanese();
                    return false;
                }
                if (cur == Plugin.LangCode)
                {
                    sgm.SetString(Plugin.SaveKey, "en");
                    var loc = Loc();
                    if (loc != null) loc.SetLanguage(eLanguage.English);
                    return false;
                }
            }
            catch (Exception e) { Plugin.Log.LogError("言語の切り替えに失敗しました: " + e); }
            return true;
        }

        // プレーヤー名の取得で例外になったら、Windows のユーザー名（最大 16 文字）を返して覚えておく
        static Exception GetUserName_Finalizer(Exception __exception, ref string __result)
        {
            if (__exception == null) return null;
            string n = Environment.UserName ?? string.Empty;
            if (n.Length > 16) n = n.Substring(0, 16);
            __result = n;
            Traverse.Create(typeof(Secur32)).Field("userName").SetValue(n);
            return null;
        }

        // セーブデータを読み込んだ時点で、日本語が選ばれていれば（言語ボタンの画面を開く前から）日本語にする
        static void SaveLoad_Postfix()
        {
            try
            {
                if (Plugin.IsJapaneseSelected() && Loc() != null) SetJapanese();
            }
            catch (Exception e) { Plugin.Log.LogError("起動時の言語の反映に失敗しました: " + e); }
        }
    }

    // ------------------------------------------------------------------ フォント
    internal static class JpFont
    {
        static TMP_FontAsset font;
        static bool failed;

        public static TMP_FontAsset Get()
        {
            if (!ReferenceEquals(font, null) && font != null) return font;
            if (failed) return null;
            try { font = Create(); }
            catch (Exception e)
            {
                failed = true;
                Plugin.Log.LogError("日本語フォントの作成に失敗しました: " + e);
            }
            return font;
        }

        // ゲームの全フォントと TMP 全体設定のフォールバックに日本語フォントを登録する
        public static void RegisterFallbacks()
        {
            var all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            if (all == null || all.Length == 0) return; // TMP がまだ読み込まれていない
            var jp = Get();
            if (ReferenceEquals(jp, null)) return;
            foreach (var fa in all)
            {
                if (fa == null || ReferenceEquals(fa, jp)) continue;
                if (fa.fallbackFontAssets == null) fa.fallbackFontAssets = new List<TMP_FontAsset>();
                if (!fa.fallbackFontAssets.Contains(jp)) fa.fallbackFontAssets.Add(jp);
            }
            try
            {
                var list = TMP_Settings.fallbackFontAssets;
                if (list != null && !list.Contains(jp)) list.Add(jp);
            }
            catch { }
        }

        static TMP_FontAsset Create()
        {
            string path = Path.Combine(Plugin.Dir, Plugin.FontFile.Value);
            using (var fs = File.OpenRead(path))
            using (var gz = new GZipStream(fs, CompressionMode.Decompress))
            using (var br = new BinaryReader(gz))
            {
                if (Encoding.ASCII.GetString(br.ReadBytes(4)) != "VSDF" || br.ReadInt32() != 1)
                    throw new IOException("フォントファイルの形式が違います: " + path);
                string family = Encoding.UTF8.GetString(br.ReadBytes(br.ReadInt32()));
                var f = new float[14];
                for (int i = 0; i < f.Length; i++) f[i] = br.ReadSingle();
                int atlasW = (int)f[12], atlasH = (int)f[13];

                var fi = new FaceInfo();
                fi.Name = family;
                fi.PointSize = f[0];
                fi.Scale = 1f;
                fi.LineHeight = f[1];
                fi.Baseline = 0f;
                fi.Ascender = f[2];
                fi.Descender = f[3];
                fi.CapHeight = f[4];
                fi.CenterLine = 0f;
                fi.Underline = f[5];
                fi.UnderlineThickness = f[6];
                fi.strikethrough = f[7];
                fi.strikethroughThickness = f[6];
                fi.SuperscriptOffset = f[8];
                fi.SubscriptOffset = f[9];
                fi.SubSize = 0.5f;
                fi.TabWidth = f[10];
                fi.Padding = f[11];
                fi.AtlasWidth = atlasW;
                fi.AtlasHeight = atlasH;

                int n = br.ReadInt32();
                var glyphs = new TMP_Glyph[n];
                for (int i = 0; i < n; i++)
                {
                    var g = new TMP_Glyph();
                    g.id = br.ReadInt32();
                    g.x = br.ReadSingle(); g.y = br.ReadSingle();
                    g.width = br.ReadSingle(); g.height = br.ReadSingle();
                    g.xOffset = br.ReadSingle(); g.yOffset = br.ReadSingle();
                    g.xAdvance = br.ReadSingle();
                    g.scale = 1f;
                    glyphs[i] = g;
                }
                fi.CharacterCount = n;

                byte[] pixels = br.ReadBytes(atlasW * atlasH);
                var tex = new Texture2D(atlasW, atlasH, TextureFormat.Alpha8, false, true);
                tex.name = family + " Atlas";
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.LoadRawTextureData(pixels);
                tex.Apply(false, true); // GPU に送ってメモリ上のコピーは捨てる
                tex.hideFlags = HideFlags.DontUnloadUnusedAsset;

                var fa = ScriptableObject.CreateInstance<TMP_FontAsset>();
                fa.name = family + " SDF (PumpedBMXJP)";
                fa.hideFlags = HideFlags.DontUnloadUnusedAsset;
                fa.fontAssetType = TMP_FontAsset.FontAssetTypes.SDF;
                fa.AddFaceInfo(fi);
                fa.AddGlyphInfo(glyphs);
                fa.AddKerningInfo(new KerningTable());
                fa.atlas = tex;
                fa.material = MakeMaterial(tex, fi.Padding, fa.name);
                fa.fallbackFontAssets = new List<TMP_FontAsset>();
                fa.hashCode = TMP_TextUtilities.GetSimpleHashCode(fa.name);
                fa.materialHashCode = TMP_TextUtilities.GetSimpleHashCode(fa.material.name);
                fa.ReadFontDefinition();
                Plugin.Log.LogInfo(string.Format("日本語フォントを作成しました: {0}（{1} 文字, {2}x{3}）", family, n, atlasW, atlasH));
                return fa;
            }
        }

        static Material MakeMaterial(Texture2D tex, float padding, string name)
        {
            // ゲームのフォントのマテリアルを複製して、シェーダー等の設定を合わせる
            Material mat = null;
            foreach (var fa in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (fa != null && fa.material != null && fa.name.StartsWith("LiberationSans")) { mat = new Material(fa.material); break; }
            }
            if (mat == null)
            {
                var sh = Shader.Find("TextMeshPro/Distance Field");
                if (sh == null) sh = Shader.Find("TextMeshPro/Mobile/Distance Field");
                mat = new Material(sh);
            }
            mat.name = name + " Material";
            mat.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mat.SetTexture("_MainTex", tex);
            mat.SetFloat("_TextureWidth", tex.width);
            mat.SetFloat("_TextureHeight", tex.height);
            mat.SetFloat("_GradientScale", padding + 1f);
            mat.SetFloat("_WeightNormal", 0f);
            mat.SetFloat("_WeightBold", 0.5f);
            ShaderUtilities.UpdateShaderRatios(mat);
            return mat;
        }
    }
}

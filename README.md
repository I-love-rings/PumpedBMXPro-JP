# Pumped BMX Pro 日本語化パッチ（非公式）

PC 版「Pumped BMX Pro」（Amazon Games 版）のメニュー・チュートリアル・チャレンジ・技名などを日本語で表示する非公式パッチと、その翻訳・ビルド用のツールです。

PC 版には言語を選ぶ画面が無いため、パッチを入れると常に日本語で表示されます。日本語フォントは [Zen Maru Gothic](https://github.com/googlefonts/zen-marugothic)（Bold）を使用しています。

## 使い方

1. [Releases](../../releases) から `PumpedBMXPro_JP_Patch_v1.0.0.zip` などの zip をダウンロードして展開
2. 中身（`BepInEx` フォルダ、`winhttp.dll`、`doorstop_config.ini` など）をすべてゲームフォルダ（`PumpedBMXPro.exe` がある場所）にコピー
   - 例: `D:\Amazon Games\Library\Pumped BMX Pro\`
3. ゲームを起動すると日本語で表示されます

初回起動時は BepInEx の準備で起動が少し遅くなります。

### 英語に戻す（パッチを入れたまま）

一度起動すると `BepInEx\config\jp.ilovering.pumpedbmxjp.cfg` ができます。`AlwaysJapanese = true` を `false` にして、ゲームを起動し直してください。

### アンインストール

ゲームフォルダから `winhttp.dll` / `doorstop_config.ini` / `.doorstop_version` / `日本語化パッチ_README.txt` / `BepInEx` フォルダを削除してください。ゲームのファイルは書き換えていません。セーブデータにも影響しません。

## しくみ

- ゲームの文字列は `sharedassets0.assets` 内の XML（`<text key="..." en="..." fr="..."/>`）にあり、`Curve.Localisation.Localiser` が言語コードの属性を読み込みます。日本語（`ja`）の枠はゲームのコードにありますが、使える言語が `en fr es de ru` に限られています。
- [BepInEx 5](https://github.com/BepInEx/BepInEx) のプラグイン（`PumpedBMXJP.dll`）が、使える言語に日本語を加え、英語を読み込んだうえで `translation_ja.tsv`（キーと日本語訳のみ）の訳で上書きします。訳の無い項目は英語で表示されます。
- ゲームの TextMeshPro は旧版で動的フォントに対応していないため、Zen Maru Gothic から作った SDF アトラス（`ZenMaruGothic-Bold.sdf.bytes`）で TMP のフォントを組み立て、ゲームの全フォントのフォールバックに登録しています。
- 訳文を編集した場合は、ゲーム中に **F10** キーで読み直せます（画面を開き直すと反映されます）。
- ついでに、タイトル画面右上のプレーヤー名が「WWWW…」のままになるゲーム側の不具合（Windows のユーザー名が 16 文字未満だと例外になる）も直しています。
- **ゲームのデータ（英語原文・画像など）はこのリポジトリにも配布ファイルにも含まれていません。**

## 翻訳の作り方

表記揺れが出ないよう、次の3段構えで訳しています。

1. **技名・レベルチャレンジ**（約320件）: `tools/make_rule_ja.py` が用語集から規則で組み立てます。ゲーム内のコンボ表示に合わせて「Do a 360 tailwhip to barspin → 360 テールウィップ > バースピンを決める」のように同じ文型・同じ訳語になります。
2. **メニュー・チュートリアル・解放メッセージなど**: `tools/manual_ja.json`（キーごとの手動訳）で確定。
3. **残り**: ローカル LLM（[Ollama](https://ollama.com/) + `mitmul/plamo-2-translate:Q4_K_M`）で下訳。用語集の語は翻訳前に保護して同じ訳語に戻し、`normalize_ja.tsv` の後処理ルールを適用、表記揺れレポートを出力します。

手順:

1. `src/extract_en_strings.py` でお手持ちのゲームから英語原文を抽出（`tools/en_strings.json`）
2. `tools/make_rule_ja.py` で規則訳を作成
3. `tools/translate_with_ollama.bat`（`ollama_translate.py`）で翻訳 → `consistency_report.txt` を確認
4. `src/build_atlas.py` で SDF アトラスを作成、`src/build_plugin.py` でプラグインをビルド
5. `tools/make_release.py` で配布用フォルダに反映して zip を作成

| ファイル | 内容 |
|---|---|
| `src/PumpedBMXJP.cs` | BepInEx プラグイン本体（日本語の追加、訳文の読み込み、フォント、プレーヤー名表示の修正） |
| `src/build_plugin.py` | プラグインのビルド（.NET Framework の csc を使用、ゲームの `Managed` フォルダを参照） |
| `src/SdfAtlasGen.cs` / `src/build_atlas.py` | TTF から旧 TextMeshPro 用の SDF アトラスを作るツール（WPF を使用） |
| `src/extract_en_strings.py` | ゲームの `sharedassets0.assets` から英語原文を抽出 |
| `tools/glossary_ja.tsv` | 手動用語集（技名・パーツ名・ゲーム用語） |
| `tools/make_rule_ja.py` | 技名・チャレンジ文を規則で組み立て |
| `tools/manual_ja.json` | キー単位の手動訳（最優先。`"="` は英語のまま） |
| `tools/ollama_translate.py` | Ollama による翻訳・用語統一・後処理・表記揺れレポート |
| `tools/normalize_ja.tsv` | 訳文の後処理ルール（正規表現） |
| `tools/make_charset.py` | アトラスに入れる文字セット（訳文の文字 + JIS 第1水準） |
| `fonts/` | Zen Maru Gothic Bold と OFL |
| `dist/` | 配布 zip の中身（BepInEx、ビルド済みプラグイン、SDF フォント、訳文 `translation_ja.tsv`） |

## リリース

`v*` のタグを push すると GitHub Actions（`.github/workflows/release.yml`）が `dist/` を zip にして Release を作成・添付します。プラグインのビルドにはゲーム本体の DLL が必要なため、ビルドは手元で行い、`tools/sync_github.py` で `dist/` を更新してからコミットします。

## 注意

- 非公式パッチです。自己責任でご利用ください。
- Amazon Games 版を対象に作成・動作確認しています。
- ゲームのアップデートで文字列が追加・変更された場合、その部分は英語で表示されます。

## ライセンス

- ソースコード・翻訳データ: MIT License（`LICENSE`）
- Zen Maru Gothic: Copyright 2021 The Zen Maru Gothic Project Authors, SIL Open Font License 1.1（`fonts/OFL.txt`）。同梱の SDF アトラスはこのフォントから作った派生データで、同じ OFL で配布します。
- BepInEx: MIT License
- Pumped BMX Pro は Yeah Us! Games の作品です。本パッチは開発元・販売元とは無関係です。

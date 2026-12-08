#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""GitHub 公開用フォルダ (..\github) に、公開してよいファイルだけをコピーします。
ゲームのデータや英語原文（en_strings.json、translation_ja.json、auto_glossary_ja.tsv、charset.txt）は含めません。
訳文は配布用フォルダの translation_ja.tsv（キーと日本語訳のみ）として dist/ に入ります。
先に src\build_plugin.py と tools\make_release.py を実行して、配布用フォルダを最新にしてください。
"""
import os, shutil

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
OUT = os.path.join(ROOT, "github")

COPY = [
    "README.md", "LICENSE", ".github/workflows/release.yml", "package/release_notes.md", "作業手順.txt",
    "src/PumpedBMXJP.cs", "src/build_plugin.py", "src/SdfAtlasGen.cs", "src/build_atlas.py", "src/extract_en_strings.py",
    "tools/glossary_ja.tsv", "tools/make_rule_ja.py", "tools/rule_ja.json", "tools/manual_ja.json",
    "tools/normalize_ja.tsv", "tools/ollama_translate.py", "tools/translate_with_ollama.bat",
    "tools/make_charset.py", "tools/make_release.py", "tools/make_release.bat", "tools/sync_github.py",
    "fonts/ZenMaruGothic-Bold.ttf", "fonts/OFL.txt", "fonts/AUTHORS.txt",
]

for rel in COPY:
    dst = os.path.join(OUT, rel)
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    shutil.copy2(os.path.join(ROOT, rel), dst)
    print("コピー:", rel)
# 配布用フォルダ一式を dist/ に複製（実行時に作られる config・ログは除く）。
# タグを push すると GitHub Actions がこれを zip にして Release に添付する。
DIST_OUT = os.path.join(OUT, "dist")
if os.path.isdir(DIST_OUT):
    shutil.rmtree(DIST_OUT)
shutil.copytree(os.path.join(ROOT, "配布用"), DIST_OUT,
                ignore=shutil.ignore_patterns("config", "cache", "LogOutput.log"))
print("コピー: dist/ (配布用フォルダ一式)")
with open(os.path.join(OUT, ".gitattributes"), "w", encoding="utf-8", newline="\n") as f:
    f.write("dist/** -text\nfonts/** -text\n")
print("完了:", OUT)

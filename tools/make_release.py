#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""翻訳（translation_ja.json）を配布用フォルダに反映し、配布用 zip を作ります。
  py -3 make_release.py                      … 配布用フォルダと zip を更新
  py -3 make_release.py --install "ゲームフォルダ"   … さらにゲームフォルダへコピー（動作確認用）

配布物に入れる訳文ファイル translation_ja.tsv は「キー<TAB>日本語訳」だけで、英語の原文は含めません。
訳が英語原文と同じ項目（ブランド名など）は書き出しません（ゲームが英語をそのまま表示します）。
"""
import argparse, json, os, shutil, sys, zipfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
DIST = os.path.join(ROOT, "配布用")
PLUGIN = os.path.join(DIST, "BepInEx", "plugins", "PumpedBMXJP")
VERSION = "1.0.0"
ZIP = os.path.join(ROOT, "PumpedBMXPro_JP_Patch_v%s.zip" % VERSION)
sys.stdout.reconfigure(encoding="utf-8")


def esc(s):
    return s.replace("\\", "\\\\").replace("\t", "\\t").replace("\r", "").replace("\n", "\\n")


def write_tsv():
    data = json.load(open(os.path.join(HERE, "translation_ja.json"), encoding="utf-8"))
    rows = [(r["key"], r["ja"]) for r in data if r.get("ja") and r["ja"] != r["en"]]
    os.makedirs(PLUGIN, exist_ok=True)
    with open(os.path.join(PLUGIN, "translation_ja.tsv"), "w", encoding="utf-8", newline="\n") as f:
        f.write("# Pumped BMX Pro 日本語訳（キー<TAB>訳文）。改行は \\n。ゲーム中に F10 で読み直せます。\n")
        for k, v in rows:
            f.write("%s\t%s\n" % (k, esc(v)))
    untr = sum(1 for r in data if r["en"] and not r.get("ja"))
    print("訳文 %d 件を書き出しました（未訳 %d 件）" % (len(rows), untr))


def copy_docs():
    shutil.copy(os.path.join(ROOT, "fonts", "OFL.txt"), os.path.join(PLUGIN, "OFL.txt"))
    shutil.copy(os.path.join(ROOT, "fonts", "AUTHORS.txt"), os.path.join(PLUGIN, "Zen_Maru_Gothic_AUTHORS.txt"))


def make_zip():
    if os.path.exists(ZIP):
        os.remove(ZIP)
    with zipfile.ZipFile(ZIP, "w", zipfile.ZIP_DEFLATED) as z:
        for base, _, files in os.walk(DIST):
            for fn in files:
                p = os.path.join(base, fn)
                z.write(p, os.path.relpath(p, DIST))
    print("zip を作りました: %s（%.1f MB）" % (ZIP, os.path.getsize(ZIP) / 1048576))


def install(game):
    if not os.path.exists(os.path.join(game, "PumpedBMXPro.exe")):
        sys.exit("ゲームフォルダが違います（PumpedBMXPro.exe がありません）: " + game)
    for base, _, files in os.walk(DIST):
        for fn in files:
            src = os.path.join(base, fn)
            dst = os.path.join(game, os.path.relpath(src, DIST))
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copy2(src, dst)
    print("ゲームフォルダにコピーしました: " + game)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--install", metavar="GAME_DIR")
    ap.add_argument("--no-zip", action="store_true")
    a = ap.parse_args()
    write_tsv()
    copy_docs()
    if not a.no_zip:
        make_zip()
    if a.install:
        install(a.install)


if __name__ == "__main__":
    main()

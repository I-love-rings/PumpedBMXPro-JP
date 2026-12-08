#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""ゲームの sharedassets0.assets から文字列テーブル（XML の TextAsset）を取り出し、
英語原文を tools\en_strings.json に書き出します（英語原文は配布物には含めません）。
  py -3 extract_en_strings.py ["ゲームフォルダ"]
"""
import json, os, sys, xml.etree.ElementTree as ET
HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
GAME = sys.argv[1] if len(sys.argv) > 1 else r"D:\Amazon Games\Library\Pumped BMX Pro"
data = open(os.path.join(GAME, "PumpedBMXPro_Data", "sharedassets0.assets"), "rb").read()
out, i = [], 0
while True:
    i = data.find(b"<rooting>", i)
    if i < 0: break
    j = data.find(b"</rooting>", i) + len(b"</rooting>")
    # 直前の TextAsset 名（m_Name）を探す
    head = data[max(0, i - 200):i]
    x = head.rfind(b"<?xml")
    pre = head[:x if x >= 0 else None]
    pos = {c: pre.rfind(c) for c in (b"common_strings", b"platform_strings", b"stringtable")}
    table = max(pos, key=pos.get).decode()
    root = ET.fromstring(data[i:j].decode("utf-8"))
    for t in root.iter("text"):
        k = t.get("key")
        if not k: continue
        en = t.get("en", t.get("all"))
        if en is None: continue
        out.append({"table": table, "key": k, "en": en, "all": "all" in t.attrib})
    i = j
os.makedirs(os.path.join(ROOT, "tools"), exist_ok=True)
json.dump(out, open(os.path.join(ROOT, "tools", "en_strings.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
sys.stdout.reconfigure(encoding="utf-8")
print(len(out), "件", sum(len(x["en"]) for x in out), "文字")

#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""SDF アトラスに入れる文字セット（charset.txt）を作ります。
  訳文（translation_ja.json）で使われている文字
  + ASCII + Latin-1 + 記号類 + JIS X 0208 の非漢字（1〜8区）と第1水準漢字（16〜47区）
  （訳文を手で直して新しい漢字を使っても □ にならないよう、第1水準はすべて入れておく）
  py -3 make_charset.py [出力先]
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "charset.txt")
chars = set(chr(i) for i in range(0x20, 0x7F)) | set(chr(i) for i in range(0xA0, 0x100))
chars.update("→←↑↓・…—―〜～！？、。「」『』（）【】：；＆＋－＝％＃＠￥")
for r in json.load(open(os.path.join(HERE, "translation_ja.json"), encoding="utf-8")):
    if r.get("ja"):
        chars.update(r["ja"])
for ku in list(range(1, 9)) + list(range(16, 48)):
    for ten in range(1, 95):
        try:
            chars.add(bytes([0xA0 + ku, 0xA0 + ten]).decode("euc_jp"))
        except UnicodeDecodeError:
            pass
chars = sorted(ch for ch in chars if 0x20 <= ord(ch) <= 0xFFFF and ch != "　")
chars.append("　")
with open(OUT, "w", encoding="utf-8") as f:
    f.write("".join(chars))
print("%d 文字を %s に書き出しました" % (len(chars), OUT))

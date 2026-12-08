#!/usr/bin/env python3
# -*- coding: utf-8 -*-
r"""技名（Trick Names/*）とレベルチャレンジ（Level Challenges/*）の訳を、用語集から規則で組み立てます。
AI 翻訳に任せると「バースピン／バー・スピン」「〜を決めろ／〜をする」のように揺れるため、
定型文はすべてここで同じ文型・同じ訳語にそろえます。

  py -3 make_rule_ja.py      → rule_ja.json を出力（ollama_translate.py が手動訳の次に優先して使う）

文型（例）
  Do a 360 tailwhip to barspin          → 360 テールウィップ > バースピンを決める
  Do 3 backflips in one run             → 1回の走行でバックフリップを3回決める
  Photo of a no hander                  → カメラマンの前でノーハンダーを決める
  Ring the bell with a tailwhip         → テールウィップでベルを鳴らす
  X-up the gap / Clear the gap with ... → ギャップでエックスアップを決める / ...でギャップを越える
  Turndown for 3 seconds in one run     → 1回の走行でターンダウンを合計3秒キープする
組み立てられなかった項目は一覧を表示します（manual_ja.json で手動訳するか、Ollama に任せます）。
"""
import json, os, re, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.stdout.reconfigure(encoding="utf-8")

MODIFIERS = {"double": "ダブル", "triple": "トリプル", "quadruple": "クアッド", "quad": "クアッド", "insane": "インセイン"}
SPINS = {str(n) for n in range(180, 3601, 180)}
NUM_WORDS = {"two": 2, "three": 3, "four": 4, "five": 5}
JA_NUM = {1: "1", 2: "2", 3: "3"}
ARROW = " > "  # ゲーム内のコンボ表示（UIController.CreateCurrentTrickText）と同じ区切り
VERB = "を決める"

# 場所の言い回し（"the gap" など）→ 日本語
PLACES = [
    (r"the roller gap", "ローラーギャップ"),
    (r"the gap", "ギャップ"),
    (r"a jump", "ジャンプ"),
    (r"the (?:last|final) jump", "最後のジャンプ"),
    (r"the first jump", "最初のジャンプ"),
    (r"the last roller", "最後のローラー"),
    (r"every jump", "すべてのジャンプ"),
    (r"every rail", "すべてのレール"),
    (r"all 3 rails", "3本のレールすべて"),
    (r"both logs", "2本の丸太の両方"),
    (r"the logs", "丸太"),
    (r"the platform", "台"),
    (r"the plank", "板"),
    (r"the car", "車"),
    (r"the finish line", "ゴールライン"),
]
PLACE_RE = "(?:%s)" % "|".join(p for p, _ in PLACES)


def place_ja(s):
    for p, ja in PLACES:
        if re.fullmatch(p, s, re.I):
            return ja
    return None


def load_glossary():
    g = {}
    with open(os.path.join(HERE, "glossary_ja.tsv"), encoding="utf-8-sig") as f:
        for line in f:
            line = line.rstrip("\r\n")
            if not line or line.startswith("#") or "\t" not in line:
                continue
            a, b = line.split("\t", 1)
            g[a.strip().lower()] = b.strip()
    return g


GLOSS = load_glossary()
TRICK_WORDS = {k: v for k, v in GLOSS.items()}
TRICK_WORDS.update(MODIFIERS)
TRICK_WORDS["50-50"] = "50-50"
MAX_WORDS = max(len(k.split()) for k in TRICK_WORDS)


def lookup(phrase):
    p = phrase.lower()
    for cand in (p, p[:-1] if p.endswith("s") else None, p[:-2] if p.endswith("es") else None):
        if cand and cand in TRICK_WORDS:
            return TRICK_WORDS[cand]
    return None


def one_trick(s):
    """'oppo 360 double tailwhip' → 'オッポ360ダブルテールウィップ' のように 1 つの技を訳す（失敗時 None）"""
    words = s.strip().split()
    out = []  # (種類, 訳)
    i = 0
    while i < len(words):
        w = words[i]
        bare = w.lower().rstrip("s") if w.lower().rstrip("s") in SPINS else w.lower()
        if bare in SPINS:
            out.append(("num", bare))
            i += 1
            continue
        for n in range(min(MAX_WORDS, len(words) - i), 0, -1):
            ja = lookup(" ".join(words[i:i + n]))
            if ja:
                kind = "mod" if " ".join(words[i:i + n]).lower() in MODIFIERS else "word"
                out.append((kind, ja))
                i += n
                break
        else:
            return None
    # 連結: 修飾語（ダブル等）は次の語にくっつける（ゲームの技名 "double barspin" → ダブルバースピン と同じ）。
    # それ以外（回転数・オッポ・技）の間はゲーム内のコンボ表示と同じく半角スペース
    res = ""
    for idx, (kind, ja) in enumerate(out):
        res += ja
        if idx + 1 < len(out) and kind != "mod":
            res += " "
    return res


def trick_chain(s):
    """'A to B to C' → 'A → B → C'"""
    parts = re.split(r"\s+to\s+", s.strip(), flags=re.I)
    jas = [one_trick(p) for p in parts]
    if any(j is None for j in jas):
        return None
    return ARROW.join(jas)


def count_and_trick(s):
    """'3 backflips' / 'two toothpicks' / '8 360 no foot can-cans' → (回数, 技)。回数でなければ None"""
    m = re.match(r"^(\d+|two|three|four|five)\s+(.+)$", s, re.I)
    if not m:
        return None
    n = m.group(1).lower()
    if n in SPINS:
        return None  # "720 can can" の 720 は回転数（技の一部）。"8 360 ..." は 8 回
    cnt = NUM_WORDS.get(n, n)
    t = trick_chain(m.group(2))
    return (cnt, t) if t else None


def challenge(en):
    s = en.strip()
    m = re.fullmatch(r"Complete (?:the )?level", s, re.I)
    if m:
        return "コースを完走する"
    m = re.fullmatch(r"Complete the level in (\d+) jumps", s, re.I)
    if m:
        return "ジャンプ%s回以内でコースを完走する" % m.group(1)
    m = re.fullmatch(r"Do (\d+|two) tricks in one line", s, re.I)
    if m:
        return "1ラインでトリックを%s回つなげる" % NUM_WORDS.get(m.group(1).lower(), m.group(1))
    m = re.fullmatch(r"Do (?:an?\s+)?(.+?) in one run", s, re.I)
    if m:
        ct = count_and_trick(m.group(1))
        if ct:
            return "1回の走行で%sを%s回決める" % (ct[1], ct[0])
    m = re.fullmatch(r"Ring the bell with an? (.+)", s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            return "%sでベルを鳴らす" % t
    m = re.fullmatch(r"Photo of an? (.+)", s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            return "カメラマンの前で%s%s" % (t, VERB)
    m = re.fullmatch(r"(?:Clear|Jump) (%s) with an? (.+)" % PLACE_RE, s, re.I)
    if m:
        t = trick_chain(m.group(2))
        if t:
            return "%sで%sを越える" % (t, place_ja(m.group(1)))
    m = re.fullmatch(r"Do an? (.+?) (?:over|off) (%s)" % PLACE_RE, s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            return "%sで%s%s" % (place_ja(m.group(2)), t, VERB)
    m = re.fullmatch(r"(.+?) (?:for|over) (\d+) seconds (total|in one run)", s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            pre = "1回の走行で" if m.group(3).lower() == "in one run" else ""
            return "%s%sを合計%s秒キープする" % (pre, t, m.group(2))
    m = re.fullmatch(r"Do an? (.+)", s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            return t + VERB
    m = re.fullmatch(r"Do (.+)", s, re.I)
    if m:
        ct = count_and_trick(m.group(1))
        if ct:
            return "%sを%s回決める" % (ct[1], ct[0])
        t = trick_chain(m.group(1))
        if t:
            return t + VERB
    m = re.fullmatch(r"(.+?) (?:off )?(%s)" % PLACE_RE, s, re.I)
    if m:
        t = trick_chain(m.group(1))
        if t:
            return "%sで%s%s" % (place_ja(m.group(2)), t, VERB)
    return None


def main():
    src = json.load(open(os.path.join(HERE, "en_strings.json"), encoding="utf-8"))
    out, fail = {}, []
    for it in src:
        k, en = it["key"], it["en"]
        if k.startswith("Trick Names/"):
            ja = trick_chain(en) if re.search(r"[A-Za-z]", en) else en
        elif k.startswith("Level Challenges/"):
            ja = challenge(en)
        else:
            continue
        if ja is None:
            fail.append((k, en))
        else:
            out[k] = ja
    with open(os.path.join(HERE, "rule_ja.json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=1)
    print("規則で組み立てた訳: %d 件 → rule_ja.json" % len(out))
    if fail:
        print("組み立てられなかった項目（manual_ja.json で手動訳するか Ollama に任せます）: %d 件" % len(fail))
        for k, en in fail:
            print("  %s\t%s" % (k, en))


if __name__ == "__main__":
    main()

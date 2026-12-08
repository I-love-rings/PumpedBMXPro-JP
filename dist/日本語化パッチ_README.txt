Pumped BMX Pro 非公式日本語化パッチ v1.0.0
===========================================

■ 対応
  Windows 版（Amazon Games 版で動作確認）。同じ Unity 構成の Steam 版でも動く見込みです。

■ インストール
  1. このフォルダの中身（BepInEx フォルダ、winhttp.dll、doorstop_config.ini）を
     すべてゲームフォルダ（PumpedBMXPro.exe がある場所）にコピーします。
       例: D:\Amazon Games\Library\Pumped BMX Pro\
  2. ゲームを起動すると日本語で表示されます（言語の選択は不要です）。
     ※ 初回起動時は BepInEx の準備で起動が少し遅くなります。

■ 英語に戻すには（パッチを入れたまま）
  一度ゲームを起動すると BepInEx\config\jp.ilovering.pumpedbmxjp.cfg ができます。
  その中の  AlwaysJapanese = true  を  false  に変えて保存し、ゲームを起動し直してください。

■ アンインストール
  ゲームフォルダから以下を削除してください。セーブデータには影響しません。
    winhttp.dll / doorstop_config.ini / .doorstop_version / 日本語化パッチ_README.txt / BepInEx フォルダ

■ 内容
  - ゲームのファイルは書き換えません。BepInEx のプラグインが、ゲームの言語「ja」として
    日本語の訳文を読み込ませます（訳の無い項目は英語で表示されます）。
  - 日本語の文字は Zen Maru Gothic（Bold）で表示します。
  - 訳文は BepInEx\plugins\PumpedBMXJP\translation_ja.tsv（キー<TAB>訳文）です。
    編集した場合、ゲーム中に F10 キーで読み直せます（画面を開き直すと反映されます）。
  - 技名・チャレンジ文は「360テールウィップ → バースピンを決める」のように表記をそろえています。

■ 既知の制限
  - 画像として描かれた文字や、ローカライズ機能を通らない一部の表示は英語のままです。
  - ゲームのアップデートで文字列が追加・変更された場合、その部分は英語で表示されます。

■ 使用ソフト・ライセンス
  - BepInEx 5 (MIT License) https://github.com/BepInEx/BepInEx
    ライセンス全文: BepInEx\BepInEx_LICENSE.txt
  - Zen Maru Gothic (SIL Open Font License 1.1)
    Copyright 2021 The Zen Maru Gothic Project Authors (https://github.com/googlefonts/zen-marugothic)
    ライセンス全文: BepInEx\plugins\PumpedBMXJP\OFL.txt
    ※ 同梱の ZenMaruGothic-Bold.sdf.bytes は Zen Maru Gothic から作った派生フォントデータです（OFL に基づき配布）。
  - 本パッチは非公式のファン翻訳です。開発元・販売元とは関係ありません。
    本パッチの使用により生じた問題について作者は責任を負いません。

■ 更新履歴
  v1.0.0  初版

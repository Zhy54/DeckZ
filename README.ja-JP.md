<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.0

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.0/DeckZ-1.0.0.0-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

Zhy54 が開発する Windows 用ランチャーです。ウィンドウを最前面に固定すると、複数のアプリを続けて起動できます。

## 開発の経緯

Apollo199999999 の LauncherX がグリッド、検索、グループ機能の基盤です。直接の派生元である SIRIZ の SLauncher で色付きタブと言語切り替えが加わりました。DeckZ は私の SLauncher-ChS から独立した MIT ライセンスのプロジェクトです。

## DeckZ の追加機能

- 起動後の最小化と、閉じたときにタスクバーに残す設定を個別に変更できます。中クリックで今回だけ最小化の設定を反転できます。右クリックメニューにもその動作が表示されます。
- 最小化ボタンの左にあるピンの先端が灰色に塗られていると、最前面に固定されています。Windows 起動時の自動実行は任意です。
- 左揃え、中央揃えに加え、左右の余白が等しくなる固定列を選べます。タイル幅（80～240、初期値 120）、フォント、文字サイズ（10～24）を変更できます。
- マウスを重ねると説明が表示されます。空欄ならリンクを表示します。編集画面のサイズを変更でき、リンクと起動引数は折り返して表示されます。

## 使い方と移行

ZIP 全体を展開し、`app` と同じ場所にある `DeckZ.exe` を実行します。再度起動すると既存のウィンドウが表示されます。保存先は `%LOCALAPPDATA%\DeckZ\UserCache` です。SLauncher-ChS で `.slauncherbackup` をエクスポートし、終了します。DeckZ の設定から信頼できるバックアップを読み込み、完全に終了してから再起動してください。元の設定は `UserCache.previous-*` に残ります。外部ファイルのパスを維持し、併用時は異なるショートカットキーを指定してください。

## 翻訳について

簡体字中国語と追加の英語表記には AI を活用しました。日本語と韓国語は上流の翻訳を引き継ぎ、追加・変更部分には AI 翻訳を使用しています。母語話者による全面的な確認は未実施です。4 言語それぞれ 194 件のキー、書式のプレースホルダー、ファイルフィルターを照合しました。

## ビルド

Windows x64、.NET 8 SDK、Windows SDK、Python 3.10 以上が必要です。出力先には新しいフォルダーを指定してください。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)

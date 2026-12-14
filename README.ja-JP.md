<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.1/DeckZ-1.0.0.1-x64.zip) · [バージョン履歴](changelog/README.md) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ は、アプリやフォルダー、ウェブサイトをタブで整理して検索できる Windows 用ランチャーです。エディター、ターミナル、プロジェクトフォルダーを同じタブにまとめておくと、作業を始めるときに続けて開けます。

## 開発の経緯

DeckZ は [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) から派生し、Zhy54 が MIT ライセンスの下で独立して開発しています。グリッド、検索、グループ機能は Apollo199999999 の [LauncherX](https://github.com/Apollo199999999/LauncherX)、色付きタブと言語切り替えは SIRIZ の [SLauncher](https://github.com/siriz/SLauncher) に由来します。

## 主な機能

### 項目の整理と起動

- 用途ごとにタブを色分けし、関連する項目をドラッグしてグループにまとめられます。項目にマウスを重ねると説明が、説明が空欄ならリンクが表示されます。編集画面はサイズ変更が可能で、長いリンクや起動引数は折り返して表示されます。
- 項目の起動後に最小化するかどうかと、閉じたときにタスクバーに残すかどうかを個別に設定できます。中クリックまたは右クリックメニューで、今回だけ最小化の設定を反転できます。
- タイトルバーのピンで最前面に固定できます。ピンの先端が灰色に塗られていると固定中です。再度起動すると既存のウィンドウが表示されます。設定はメインウィンドウと同じ画面に開きます。

### ウィンドウサイズ

**最大 5 件のサイズを保存できます。** 通常表示でウィンドウの大きさを調整し、ズームスライダー横の保存ボタンを押すと、最初の空き枠に登録されます。番号をクリックすると、位置やアイコンの倍率を変えずに幅と高さを復元できます。

- 番号を約 0.4 秒長押しし、空き枠にドラッグすると移動、別の番号にドラッグすると入れ替えができます。空きがない場合は、右クリックで 1 件削除してから保存してください。
- 番号を右クリックして「プリセットをロック」を選ぶと、削除や移動を防げます。
- 保存ボタン横の鍵をクリックすると、サイズ変更、最大化、全画面への切り替え、プリセットの適用が無効になります。もう一度クリックすると解除できます。

### グリッドと文字

左揃え、中央揃え、左右の余白を均等にする固定列を選べます。固定列では最後の行も上の行と列が揃います。ウィンドウの幅に応じてタイルを少し狭めて列を増やし、ドラッグの方向を反転しても列数が頻繁に変わらないようにしています。

タイル幅は 80～240（初期値 120）、文字サイズは 10～24 で、フォントも選べます。アイコンの倍率は下部のスライダーで調整します。

## 使い方と移行

**初回起動**　ZIP 全体を展開し、`app` フォルダーと同じ場所にある `DeckZ.exe` を実行します。Windows 起動時の自動実行は初期設定でオフです。

**更新**　通知領域から DeckZ を終了し、新しいフォルダーに ZIP を展開して起動します。`%LOCALAPPDATA%\DeckZ\UserCache` の設定が引き継がれます。パスが変わった場合はショートカットと自動起動の設定を確認してください。

**SLauncher-ChS からの移行**　SLauncher-ChS で `.slauncherbackup` をエクスポートして終了します。DeckZ の設定から信頼できるバックアップを読み込み、通知領域から終了して再起動します。現在の設定は置き換えられ、元の設定は同じ階層の `UserCache.previous-*` に残ります。外部ファイルのパスを維持し、併用時は異なるグローバルショートカットを指定してください。

**サイトアイコン**　設定のキャッシュ保存場所で「フォルダーを変更」を選ぶと、指定先の `DeckZ.FaviconCache` にアイコンがコピーされ、元のファイルも残ります。既定の場所にも戻せます。キャッシュを消去すると専用フォルダー直下の PNG が削除されるため、他の画像は置かないでください。

## 翻訳について

簡体字中国語と追加の英語表記には AI を活用しました。日本語と韓国語は上流の翻訳を引き継ぎ、追加・変更部分には AI 翻訳を使用しています。母語話者による全面的な確認は未実施です。4 言語それぞれ 218 件のキー、書式のプレースホルダー、ファイルフィルターを照合しました。

## ビルド

Windows x64、.NET 8 SDK、Windows SDK、Python 3.10 以上が必要です。出力先には新しいフォルダーを指定してください。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)

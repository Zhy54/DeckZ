<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.2.3/DeckZ-1.0.2.3-x64.zip) · [リリースノート](https://github.com/Zhy54/DeckZ/releases/tag/v1.0.2.3) · [バージョン履歴](changelog/README.md)

DeckZ は Windows 用のデスクトップランチャーです。アプリ、ファイル、フォルダー、Web サイトを色分けしたタブやグループにまとめ、グリッド、リスト、自由配置、検索から開けます。

![検索欄と色分けされたタブの下に、アプリ、フォルダー、ファイル、Web サイトを並べたホーム画面](docs/images/home-ja-JP.png)

この例では、ホームに作業フォルダー、週間予定のファイル、GitHub へのリンクをアプリと一緒に並べています。

[Window Shelf 1.1.3](https://github.com/Zhy54/window-shelf) と組み合わせると、サイドバーのスタートボタンを左クリックしてホームを、右クリックして有効な Win+X タブを開けるのでおすすめです。

通常の権限で起動してください。外側の `DeckZ.exe` と同じ場所に 2 つの `.flag` ファイルと `app` フォルダーを残し、Window Shelf の **Settings → Desktop** でこの実行ファイルと左右の操作を指定します。

## タブとホーム、自由配置

- タブを右クリックして閉じても内容は残ります。目次から各タブに移動したり、閉じたタブを復元したりできます。目次を隠した場合は設定から戻せます。
- 通常のタブを右クリックして「ホームに設定」を選びます。未指定の場合は表示中の最初の通常タブが開きます。バッジには付属のアイコンや自分の画像を使えます。
- 「自由配置」ではアイコンやグループを余白にドラッグすると位置が保存されます。余白を右クリックするとそのタブだけを並べ直せます。

## 使い方

Windows x64 ZIP をすべて展開して、外側の `DeckZ.exe` を実行します。同じ場所にある `app` フォルダーもそのままにします。通知領域のアイコンまたは設定したグローバルショートカットで開けます。更新前に通知領域から終了してください。既定の設定保存先は `%LOCALAPPDATA%\DeckZ\UserCache` です。実行ファイルを移動した場合はショートカットと自動起動の設定を確認してください。

## 主な機能

- **タブと表示** — タブ表示設定でグリッドとリストを切り替え、列幅、配置、フォント、文字サイズ、アイコンサイズを調整できます。リストの列数はウィンドウ幅に応じて変わります。詳細設定でタブごとの設定を有効にできます。
- **ウィンドウと起動時の動作** — 行・列単位のスナップに対応し、ウィンドウサイズを最大 5 件保存できます。起動後に DeckZ を隠すかどうかは、全体、タブ、項目ごとに指定できます。
- **Win+X タブ** — タスク スケジューラ、デバイス マネージャー、ディスクの管理、ターミナルなどを開けます。設定で表示と **Alt+X** を切り替え、削除した項目を復元できます。既定順に戻すと、追加した項目は末尾に残ります。

  ![Win+X タブにタスク マネージャーやターミナルなどを 3 列で表示した例](docs/images/winx-ja-JP.png)

- **Windows の操作** — アカウント、Windows の設定、システム検索、電源のボタンを個別に表示できます。アカウントの名前と画像は変更できます。
- **一括編集とバックアップ** — **Ctrl+Shift+E** で一括編集を開きます。**Ctrl+S** は絞り込みで非表示の項目を含むすべての下書きを保存します。バックアップ設定では定期・手動バックアップと `.slauncherbackup` の入出力に対応します。復元後は通知領域から終了し、再起動してください。

## ソースからビルド

Windows x64、.NET 8 SDK、Windows SDK、Python 3.10 以降が必要です。パッケージの出力先には新規ディレクトリを指定します。

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

DeckZ は Zhy54 が管理する SLauncher-ChS 派生プロジェクトです。追加翻訳には AI を使用しています。

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [MIT](LICENSE) · [Notices](NOTICE.txt)

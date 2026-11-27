# 改変Unity便利ツール

日本語 | [English](README.en.md)

VRChat のアバター改変をちょっと楽にする、Unity エディタ拡張です。

- **インポート強調**：直近にインポートしたアセットを、Project ウィンドウで色付けして見つけやすくします
- **Hierarchy 拡張**：Hierarchy の各行に、アクティブの ON/OFF と EditorOnly の切り替えボタンを追加します

エディタ専用のツールなので、アバターのアップロード内容には一切含まれません。

## 導入方法

### VCC（VRChat Creator Companion）から入れる（おすすめ）

1. [配布ページ](https://jifuto.github.io/KaihenUnityTools/) を開き、「VCCに追加」を押します
   - ボタンが使えない場合は、VCC の **Settings > Packages > Add Repository** に次の URL を貼り付けてください
     ```
     https://jifuto.github.io/KaihenUnityTools/index.json
     ```
2. VCC でプロジェクトの「Manage Project」を開き、**改変Unity便利ツール** を追加します

### 手動で入れる

1. [Releases](https://github.com/JIFUTO/KaihenUnityTools/releases) から `com.jifuto.kaihen-unity-tools-x.x.x.zip` をダウンロードします
2. プロジェクトの `Packages` フォルダの中に `com.jifuto.kaihen-unity-tools` というフォルダを作り、zip の中身をそこに展開します

## 使い方

### インポート強調（Project ウィンドウ）

unitypackage を入れたり、ファイルをドラッグ＆ドロップしたりすると、入ってきたアセットに色が付きます。
それを含むフォルダにも薄く色が付くので、フォルダを閉じたままでもどこに入ったか分かります。

- unitypackage は、入ったものすべて（既存ファイルの上書き更新も含む）を強調します
- ドラッグ＆ドロップなどは、それまでプロジェクトに無かったものだけを強調します
- 次にインポートすると、強調はそちらに切り替わります
- 既存アセットの保存や再インポート、他のツールの自動保存では強調は切り替わりません
- スクリプトの再コンパイルでは消えません（Unity を閉じるとリセットされます）
- 手動で消すときは **Tools > 改変Unity便利ツール > インポート強調をクリア**

### Hierarchy 拡張

Hierarchy の各行の右端に、次の 2 つが表示されます。

| 表示 | 機能 |
|---|---|
| **EO** ボタン | タグを `EditorOnly` ⇔ `Untagged` に切り替えます。EditorOnly の行はうっすら赤くなり、名前が白文字になります |
| チェックボックス | オブジェクトのアクティブ（表示）の ON/OFF を切り替えます |

- **複数選択**：選択中の行のどれかを押すと、選択中のものすべてを同じ状態に揃えます
- **Alt + クリック**：子オブジェクトもまとめて切り替えます
- **元に戻す**：どちらも Ctrl+Z で戻せます

> [!NOTE]
> EditorOnly を外すと、タグは `Untagged` になります（元が別のタグだった場合も `Untagged` になります）。

## 設定

**Edit > Preferences > 改変Unity便利ツール**（または **Tools > 改変Unity便利ツール > 設定を開く**）で変更できます。

| 項目 | 内容 |
|---|---|
| インポート強調：有効 / 強調色 | 機能の ON/OFF と色 |
| Hierarchy 拡張：有効 | 機能の ON/OFF |
| FaceEmo のボタン位置を調整 | FaceEmo の「Emo」ボタンが EO ボタンと重ならないように、FaceEmo 側のボタン位置を自動で調整します |
| EditorOnly の色 | EditorOnly の行と EO ボタンの色 |

設定は PC ごとに保存され、すべてのプロジェクトで共通です。

## 知っておくと良いこと

- **Modular Avatar などのプレビューについて**：このツールの ON/OFF は Ctrl+Z で戻せるように変更を記録するため、Modular Avatar（NDMF）のシェイプチェンジャーなどのプレビューが、切り替えた瞬間に反映されます。Inspector でチェックを切り替えたときと同じ動きです。
- **FaceEmo を使っている場合**：「Emo」ボタンの位置を調整するため、FaceEmo の設定「Emoボタン位置のオフセット」を書き換えます。このツールを削除した後に元の位置に戻したい場合は、FaceEmo の設定画面でこの値を `20` に戻してください。

## 動作環境

- Unity 2022.3（VRChat SDK 3 のプロジェクト）

## ライセンス

[MIT License](LICENSE)

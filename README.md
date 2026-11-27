# 改変Unity便利ツール

アバター改変向けの Unity エディタ拡張です。パッケージ本体は [Packages/com.jifuto.kaihen-unity-tools](Packages/com.jifuto.kaihen-unity-tools) にあります。機能の説明はそちらの README を見てください。

## VCC への追加（使う人向け）

[https://jifuto.github.io/KaihenUnityTools/](https://jifuto.github.io/KaihenUnityTools/) を開いて「VCCに追加」を押します。
または VCC の Settings > Packages > Add Repository に、次の URL を貼り付けます。

```
https://jifuto.github.io/KaihenUnityTools/index.json
```

## 公開の手順（作者向け・初回だけ）

1. GitHub に **公開（Public）リポジトリ** を作り、このフォルダの中身を push する
2. リポジトリの Settings > Secrets and variables > Actions > **Variables** に、`PACKAGE_NAME` = `com.jifuto.kaihen-unity-tools` を追加する
3. Settings > Pages > Build and deployment の **Source** を「GitHub Actions」にする
4. Actions タブで「Build Release」を実行する
   - `package.json` の version でタグとリリースが作られる
   - 続けて「Build Repo Listing」が自動で動き、VCC 用の `index.json` とページが公開される

## 更新するとき

1. `Packages/com.jifuto.kaihen-unity-tools/package.json` の `version` を上げる（例：1.0.0 → 1.0.1）
2. `CHANGELOG.md` に変更点を書く
3. push して、Actions タブで「Build Release」を実行する

VCC の利用者側には、更新版として表示されます。

## 構成

| パス | 内容 |
|---|---|
| `Packages/com.jifuto.kaihen-unity-tools/` | パッケージ本体（`package.json` がルート） |
| `.github/workflows/release.yml` | 手動実行でリリース（zip）を作る |
| `.github/workflows/build-listing.yml` | リリースを集めて VCC 用リスティングを Pages に公開する（VRChat 公式の package-list-action を使用） |
| `Website/index.html` | リスティングの紹介ページのテンプレート |

## ライセンス

MIT License

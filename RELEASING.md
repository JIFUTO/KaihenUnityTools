# リリース手順（メンテナー向け）

利用者向けの説明は [README.md](README.md) を見てください。

## 更新版を出すとき

1. `Packages/com.jifuto.kaihen-unity-tools/` のコードを修正する
2. `Packages/com.jifuto.kaihen-unity-tools/package.json` の `version` を上げる（例：1.0.0 → 1.0.1）
3. `Packages/com.jifuto.kaihen-unity-tools/CHANGELOG.md` に変更点を書く
4. commit して push する
5. GitHub の Actions タブで「Build Release」を実行する
   - `package.json` の version でタグとリリース（zip）が作られる
   - 続けて「Build Repo Listing」が自動で動き、VCC 用の `index.json` と配布ページが更新される

同じ version で「Build Release」を実行すると、既にリリース済みとしてエラーで止まります。

## リポジトリの設定（初回のみ・設定済み）

- Settings > Secrets and variables > Actions > Variables：`PACKAGE_NAME` = `com.jifuto.kaihen-unity-tools`
- Settings > Pages > Build and deployment > Source：GitHub Actions

## 構成

| パス | 内容 |
|---|---|
| `Packages/com.jifuto.kaihen-unity-tools/` | パッケージ本体（`package.json` がルート） |
| `.github/workflows/release.yml` | 手動実行でリリース（zip）を作る |
| `.github/workflows/build-listing.yml` | リリースを集めて VCC 用リスティングを Pages に公開する（VRChat 公式の package-list-action を使用） |
| `Website/index.html`, `Website/app.js` | 配布ページのテンプレート（package-list-action が両方を必要とする） |

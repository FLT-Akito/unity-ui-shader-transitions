# UI演出デモ（Unity / URP）

ゲームの UI でよく起きる4つの場面に、自作のシェーダーで演出を付けたデモです。
演出だけを並べるのではなく、「アイテムを捨てる」「敵と遭遇する」など、実際に使う場面の中で動かせます。

| ディゾルブ | ガラス割れ |
|---|---|
| ![カードが燃えるように消えていく途中](docs/images/dissolve.png) | ![画面が割れて、戦闘画面が見えてくる途中](docs/images/shatter.png) |
| アイテムを捨てると、カードだけが燃えるように消える | 敵と遭遇すると、画面が割れて戦闘画面に変わる |

| 背景ブラー | 電源オフ |
|---|---|
| ![ポーズ画面](Assets/_Project/Textures/Preview/preview_pause.png) | ![終了確認](Assets/_Project/Textures/Preview/preview_quit.png) |
| ポーズすると、後ろのゲーム画面だけがぼける | ゲームを終了すると、ブラウン管のように画面がつぶれて消える |

▶ [動画で見る（YouTube・1分）](https://youtu.be/1PybuBMcTT8)

## 動かしてみる（Windows）

Unity がなくても動かせます。[Releases](https://github.com/FLT-Akito/unity-ui-shader-transitions/releases/latest) から zip をダウンロードして展開し、`UnityPortforio.exe` を開いてください。

## 動作環境

- Unity 6000.3.5f2
- Universal Render Pipeline 17.3.0
- Windows（ほかの環境では確認していません）

## 開き方

1. このリポジトリを clone します。パッケージの取得に使うので、Git をインストールしておいてください。
2. Unity Hub から、Unity 6000.3.5f2 で開きます。
3. `Assets/_Project/Scenes/SampleScene.unity` を開いて、Play します。

剣とロボットの絵には Asset Store の素材を使っていますが、再配布できないため、このリポジトリには入っていません。
なくても簡単な図形に置き換わり、演出はすべて動きます。同じ見た目にする方法は「[見た目をそろえる](#見た目をそろえる任意)」にあります。

## 操作方法

どの画面でも、使えるキーが左下に表示されます。項目とボタンはマウスでも選べます。

| 画面 | キー | 動き |
|---|---|---|
| 最初の画面（演出を選ぶ） | ↑ ↓ / Enter | 選ぶ / 開く |
| 最初の画面（演出を選ぶ） | 1 〜 4 | 上から1〜4番目の演出を、すぐ開く |
| インベントリ（ディゾルブ） | スペース | 捨てる / もう一度 |
| フィールド（ガラス割れ） | スペース | 敵と遭遇する |
| ゲーム画面（背景ブラー） | Esc | ポーズを開く / 閉じる |
| 終了確認（電源オフ） | ← → / Enter | 選ぶ / 決定 |
| 電源オフの後 | スペース | 再起動して、最初の画面に戻る |
| インベントリ・フィールド・戦闘・終了確認 | Esc | 戻る |

- 「終了する」は演出を見せるためのもので、アプリは閉じません。ビルド版は Alt + F4 で閉じてください。
- 設定画面のスライダーは、UI の見た目だけです。音量や明るさは変わりません。

## 演出とファイル

シェーダーはすべて HLSL で書いています（Shader Graph は使っていません）。
パスは `Assets/_Project/` から書いています。

| 演出 | シェーダー | スクリプト | GPU 時間 |
|---|---|---|---|
| ディゾルブ | `Shader/UI/UIDissolve.shader` | `InventoryView.cs` | 0.56 ms |
| ガラス割れ | `Shader/UI/UIShatter.shader` | `EncounterPresenter.cs`、`EncounterView.cs` | 1.54 ms |
| 背景ブラー | `Shader/PostEffects/Blur.shader` | `Rendering/BlurRendererFeature.cs`、`PauseView.cs` | 0.73〜0.77 ms |
| 電源オフ / 再起動 | `Shader/UI/UIPowerOff.shader`、`UIPowerOn.shader` | `QuitPresenter.cs` | 0.62 ms（電源オフ） |

GPU 時間は、演出中の画面全体の平均です（2026-12-15 に RTX 3070、1920×1080、Development Build で計測）。

### 仕組み

- **ディゾルブ**: 画面を撮り、カードの範囲だけをノイズ画像に沿って消します。消える境目に近いほど強く光らせています。
- **ガラス割れ**: ボロノイ図で画面を破片に分け、ひび → 飛び散る → 落ちる、の順に動かします。静止画ではなく、フィールドをカメラで描き続けた映像を割るので、破片の中でもキャラクターが動き続けます。
- **背景ブラー**: Render Graph の Renderer Feature です。画面を 1/4 に縮め、横と縦の2回に分けてぼかします。ポーズのパネルは別の Canvas にあるので、ぼけません。
- **電源オフ**: 画面を縦に縮めて横線にし、次に横に縮めて点にして消します。再起動は、その逆の動きです。

画面の切り替えは `ScreenTransition.cs` が共通で受け持ちます。今の画面を撮り、次の画面に替えてから、撮った絵を重ねてシェーダーで消していきます。

## 設計

スクリプトは、Model・View・Presenter に分けています（MV(R)P）。

```
InputSystem_Actions（キーの割り当て）
        ↓
InputProvider（押されたことを R3 で知らせる）
        ↓
Presenter（流れを決める） ⇄ View（表示と動き、ボタンの知らせ）
        ⇅
Model（状態）
```

- **Model** は Unity に依存しないふつうの C# クラスで、状態の変化を R3 の `ReactiveProperty` で知らせます。最初の画面（`HubModel`）とインベントリ（`InventoryModel`）のように、状態がある画面だけに作っています。
- **View** は、Presenter も Model も知りません。
- **キー入力** は `InputProvider` の1か所で調べます。受け取る側は、自分の画面が出ているときだけ反応します。
- 状態の変化とボタンの知らせには R3、順番に進む演出には UniTask を使っています。

## 見た目をそろえる（任意）

次の3つ（どれも無料）を入れると、上の画像と同じ見た目になります。

| 素材 | 変わる所 |
|---|---|
| [Flat RPG Icons Pack 1: Weapons](https://assetstore.unity.com/packages/2d/gui/icons/flat-rpg-icons-pack-1-weapons-224442) | インベントリの剣 |
| [Sci-Fi Drone](https://assetstore.unity.com/packages/3d/characters/robots/sci-fi-drone-214089) | フィールドと戦闘画面のドローン |
| [Jammo Character（Mix and Jam）](https://assetstore.unity.com/packages/3d/characters/jammo-character-mix-and-jam-158456) | フィールドと戦闘画面のパイロット |

1. Asset Store で、素材を自分のアカウントに追加します。
2. Unity の Package Manager の `My Assets` から、3つを Import します。シーンには自動でつながります。
3. Jammo がピンク色になるので、`Window` → `Rendering` → `Render Pipeline Converter` で、`m_jammo_metal` と `m_jammo_eyes` の2つを URP 用に変換します。

## 使用素材とライセンス

演出、シェーダー、UI の仕組みは自作で、[MIT License](LICENSE) で公開しています。
次の素材とライブラリには、それぞれのライセンスが適用されます。

| 名前 | 使う所 | ライセンス |
|---|---|---|
| [Noto Sans JP](https://fonts.google.com/noto/specimen/Noto+Sans+JP) | 文字 | SIL Open Font License 1.1 |
| [Fantasy UI Borders](https://kenney.nl/assets/fantasy-ui-borders)（Kenney） | アイテムカードの枠 | CC0 |
| [UniTask](https://github.com/Cysharp/UniTask) 2.5.11 | 非同期処理 | MIT |
| [R3](https://github.com/Cysharp/R3) 1.3.1 | 状態の変化と操作の通知 | MIT |
| [NuGetForUnity](https://github.com/GlitchEnzo/NuGetForUnity) 4.5.0 | R3 の導入 | MIT |
| 上の Asset Store の素材3つ | 剣、ドローン、パイロット | Asset Store の規約（このリポジトリには含みません） |

## 作った人

RasterWorks（フリーランスの Unity エンジニア）
お仕事のご相談は、[rasterworks.jp](https://rasterworks.jp/) からお願いします。

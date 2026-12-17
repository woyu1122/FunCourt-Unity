# 樂子裁決所 Fun Court

下課不知道去哪裡？選好出發點、距離、興趣和預算，讓手機從符合條件的臺中地點中隨機抽一個。按「不喜歡這裡」後，這個地點會離開個人清單，直到自己恢復。

<img src="Docs/home.png" alt="嶺東周邊探索" width="235"> <img src="Docs/draw.png" alt="隨機抽一個" width="235"> <img src="Docs/unlike.png" alt="排除前的確認" width="235">

*Android 0.2.1 原型在 Unity 編輯器中的畫面。*

## 開啟專案

1. 下載或複製本儲存庫。從 Unity Hub 加入含有 `Assets`、`Packages` 與 `ProjectSettings` 的根目錄。
2. 使用 **Unity 6000.3.18f1**，安裝 Android Build Support、SDK、NDK 與 OpenJDK。第一次開啟需連網解析套件。
3. 開啟 [Main.unity](Assets/FunCourt/Scenes/Main.unity)。把 Game 視窗設為直向 9:16，按 Play。已整合全部六個模組，不需要再匯入套件。
4. 從選單選 **Fun Court > Validate assembled project**。在 Console 搜尋 `FUNCOURT_VALIDATE_PASS` 可確認場景元件、照片、圖卡及抽選範例。
5. 要建置手機版，先切換 Android 平台，再執行 **Fun Court > Build Android APK**。輸出位於 `Builds/FunCourt-0.2.1.apk`。Android 8.0 以上，ARM64。圖卡追蹤需支援 ARCore 的手機。

## 組長展示流程

先用「嶺東科技大學周邊」，清空關鍵字和個人排除，勾選「包含費用待確認的地點」。將範圍調成 3 公里，全部類別可見 7 筆，選「文藝」剩 4 筆。把彩虹村標為「不喜歡」並確認，便從其餘 3 筆等機率抽選。從「我的」開啟「管理不喜歡清單」，按「恢復候選」即可回到 4 筆。取消勾選未知費用後，這個範例會剩 0 筆。

可在「附近」檢視道路地圖，或在地點頁開啟 Google Maps。GPS 用來計算目前位置與地點的直線距離，拒絕授權仍可指定區域。地圖圖磚需要網路。

到訪互動使用 [共用海報](Assets/FunCourt/Resources/VisitTarget.png)（實體寬 18 公分）。選「我的」再選「嶺東 AR 拍攝與動態」，區分展示拍攝與 GPS 近距模式。圖卡用來顯示 3D 徽章，不負責搜尋地點。手機定位、圖卡追蹤與錄影待實機驗證。

## 六個 Unity 模組

下表依建議匯入順序排列。組員可從完整專案的 **Fun Court > Export** 選取自己的編號，另存一份 `.unitypackage`。各模組共用前面匯入的程式與素材，主場景在第 06 包。

| 編號 | 內容 | 主要檔案 |
| --- | --- | --- |
| 01 | 地點篩選、個人排除與抽選 | Core.cs、places.json |
| 02 | 品牌、美術、字型與介面 | UiKit.cs、AppBrand.cs、Logo、主視覺 |
| 03 | GPS、道路地圖與地點照片 | LocationController.cs、RoadMap.cs、PlacePhoto.cs、67 張照片 |
| 04 | 照片、影片與地點動態 | MediaCapture.cs、CommunityClient.cs、Android 拍攝外掛 |
| 05 | 到訪互動 | ArVisitController.cs、VisitLibrary、圖卡與徽章材質、XR 設定 |
| 06 | 主場景與整合 | Main.unity、FunCourtApp.cs、FunCourtSocial.cs、建置與匯出工具 |

## 資料與服務

- [67 筆地點](Assets/FunCourt/Resources/places.json)隨專案提供。64 筆費用未確認，未知費用不代表免費。見[來源與署名](DataSources/README.md)及[逐張照片紀錄](DataSources/photo-sources.json)。
- [篩選與抽選程式](Assets/FunCourt/Scripts/Core.cs)依地點 ID 去重，排除個人不喜歡的地點，再檢查類別、費用、半徑與搜尋字詞。清單依直線距離排序，抽選用 `Random.Next(候選數)` 取一個索引，無候選時不抽選。
- 個人排除與收藏用 `ProfileStore` 分檔存於手機的 `persistentDataPath/profiles`。目前有兩份本機清單，沒有會員登入或跨裝置同步。標記方式為按鈕二次確認，沒有 LLM 或理由下拉選單。
- 公開專案預設關閉雲端讀寫。照片及短片先留在本機草稿。要自行部署可參照[地點動態說明](Cloud/README.md)。雲端動態與個人排除分開保存。
- [字型授權](Assets/FunCourt/Resources/FONT-LICENSE.txt)隨附。地圖資料來自 [OpenStreetMap 貢獻者](https://www.openstreetmap.org/copyright)。

## 驗證

Unity 依編號匯出 6 個套件，並在另一個只保留必要設定與套件清單的專案依序匯入。116 個檔案的內容及 GUID 均相符。重新開啟主場景後，已在編輯器播放模式檢查探索、裁決與個人頁。完整手機測試仍待進行。

在專案根目錄用 PowerShell 分別執行 `./Tests/Run-CoreTests.ps1`、`./Tests/Run-MediaTests.ps1` 和 `./Tests/Run-DraftStorageTests.ps1`。照片資料可用 `python Tests/test_places.py` 檢查，雲端規則可用 `node Tests/cloud.test.js` 離線檢查。

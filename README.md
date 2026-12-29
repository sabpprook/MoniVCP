![MoniVCP Social Preview](demo/social-preview.png)

# MoniVCP

[![Release](https://img.shields.io/github/v/release/sabpprook/MoniVCP?display_name=tag)](https://github.com/sabpprook/MoniVCP/releases/latest)
[![Build and Release](https://github.com/sabpprook/MoniVCP/actions/workflows/release.yml/badge.svg)](https://github.com/sabpprook/MoniVCP/actions/workflows/release.yml)
[![License: MPL 2.0](https://img.shields.io/badge/License-MPL_2.0-brightgreen.svg)](LICENSE)

輕量級的 Windows 系統匣顯示器工具，透過 **DDC/CI** 直接在電腦上切換螢幕輸入源（如 DisplayPort / HDMI）與開關螢幕電源，免去伸手按螢幕 OSD 按鈕的麻煩。

---

## 介面預覽

| 主控制台（輸入來源與電源切換） | 偏好設定（快捷鍵錄製與日誌開關） |
| :---: | :---: |
| ![MoniVCP 主控制台](demo/main.png) | ![MoniVCP 偏好設定](demo/settings.png) |

---

## 功能亮點

- **一鍵切換輸入與電源**：點擊系統匣圖示開啟浮動控制台卡片，支援單一螢幕或「全部螢幕」同步操作。
- **自動偵測與本機快取**：自動讀取螢幕支援的接口與電源模式，並快取於 `settings.json`，重開程式無需再次等待硬體讀取。
- **自由錄製全域快捷鍵**：每個功能皆可獨立錄製組合鍵，自動依可用接口分配優先順序。
- **高解析度與流暢動畫**：支援 **5K High-DPI** 清晰縮放，介面動畫可達 **120+ FPS**，閒置時幾乎不佔用 CPU。
- **6 款主題與自動深淺色**：右上角即時切換 **D1–D6** 配色，並自動跟隨 Windows 淺色／深色模式。

---

## 下載與安裝

👉 **[前往 GitHub Releases 下載最新版本](https://github.com/sabpprook/MoniVCP/releases/latest)**

| 檔案名稱 | 適用平台 |
| :--- | :--- |
| `MoniVCP-v*-win-x64.zip` | Windows 64 位元（一般桌機／筆電，最常用） |
| `MoniVCP-v*-win-x86.zip` | Windows 32 位元 |
| `MoniVCP-v*-win-arm64.zip` | Windows ARM64（Snapdragon 等裝置） |
| `SHA256SUMS.txt` | 各壓縮檔的 SHA-256 校驗碼 |

> [!NOTE]
> Release 為精簡的框架相依單檔（Framework-Dependent Single-File EXE），執行前請先安裝 **[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)**。解壓後直接執行 `MoniVCP.exe` 即可常駐系統匣（壓縮檔內含 `README.md` 與 `LICENSE`）。

如需驗證下載檔案完整性，可在 PowerShell 執行：

```powershell
Get-FileHash .\MoniVCP-v*-win-x64.zip -Algorithm SHA256
```

---

## 快捷鍵設定

預設快捷鍵會自動對應目標螢幕前 **5 個**可用接口（優先序：**`DP → HDMI → USB-C → DVI → VGA`**）：

| 功能 | 預設快捷鍵 |
| :--- | :---: |
| 切換螢幕電源 | `Shift + Esc` |
| 輸入順位 1 ~ 5 | `Shift + F1` ~ `F5` |

於控制台右下角點選 **「設定」** 即可逐一修改：
- **左鍵**：點選欄位後直接按下新的組合鍵自動錄製（`Esc` 取消）
- **右鍵**：清除該欄位綁定
- **支援修飾鍵**：
  - 單鍵：左／右 `Ctrl`、`Alt`、`Shift`（獨立區分左右側）
  - 雙鍵：`Ctrl + Alt`、`Ctrl + Shift`、`Shift + Alt`

> [!TIP]
> 若只想使用右側修飾鍵（例如 `RShift + F1`）避免與遊戲或編輯器衝突，直接按住右 Shift 再按目標鍵即可自動辨識。

---

## 配色主題（D1 – D6）

| 代號 | 名稱 | 深色主色 | 淺色主色 |
| :---: | :--- | :---: | :---: |
| **D1** | 經典鈦灰藍 | `#0A84FF` | `#007AFF` |
| **D2** | 北歐冷岩靛 | `#6366F1` | `#4F46E5` |
| **D3** | 黑曜電競青（預設） | `#22D3EE` | `#0891B2` |
| **D4** | 靜謐松石綠 | `#34D399` | `#059669` |
| **D5** | 暖曜琥珀銅 | `#F59E0B` | `#C2410C` |
| **D6** | 極致黑白灰 | `#F4F4F5` | `#18181B` |

---

## 核心技術設計

- **穩定 DDC/CI 通訊**：透過 `QueryDisplayConfig` 讀取真實螢幕名稱（EDID），並正確處理 `dxva2.dll` 的 0-Based handle 與 50 ms 指令間隔重試，確保多螢幕切換穩定。
- **快取與電源模式匹配**：將螢幕原始 Capabilities 快取於本機，啟動秒開不卡頓；關機時依螢幕支援清單自動挑選最佳 VCP `0xD6` 指令（`OffButton → Off → Suspend → Standby`）。
- **混合式熱鍵引擎**：一般與雙修飾鍵交由 `NHotkey 4.0` 原生註冊；左右側獨立修飾鍵與即時錄製採用低階鍵盤掛鉤（`WH_KEYBOARD_LL`），精準辨識且絕不卡鍵。
- **High-DPI 自繪與按需動畫**：採用 `PerMonitorV2` 縮放與自繪削角元件，動畫僅於操作當下提高計時精度（~125–140 FPS），結束即刻釋放資源。

<details>
<summary><b>檢視 <code>settings.json</code> 設定檔範例與欄位說明</b></summary>

設定檔預設產生於 `MoniVCP.exe` 同目錄（無寫入權限時退回 `%LocalAppData%\MoniVCP\`），統一保存偏好設定與螢幕快取：

```json
{
  "ThemePreset": "D3",
  "EnableLogging": true,
  "Hotkeys": {
    "Power": { "Modifier": "Shift", "Key": "Escape" },
    "Inputs": [
      { "Modifier": "Shift", "Key": "F1" },
      { "Modifier": "Shift", "Key": "F2" },
      { "Modifier": "Shift", "Key": "F3" },
      { "Modifier": "Shift", "Key": "F4" },
      { "Modifier": "Shift", "Key": "F5" }
    ]
  },
  "CapabilitiesCache": []
}
```

| 欄位 | 預設值 | 說明 |
| :--- | :---: | :--- |
| `ThemePreset` | `"D3"` | 配色主題（`D1` ~ `D6`） |
| `EnableLogging` | `true` | 是否記錄 `DDC.log`（1 MB 自動輪替，可於設定頁開關） |
| `Hotkeys.Power` | `Shift+Esc` | 螢幕電源切換快捷鍵 |
| `Hotkeys.Inputs` | `Shift+F1~F5` | 依優先序對應的 5 組輸入源快捷鍵 |
| `CapabilitiesCache` | `[]` | 顯示器 DDC 能力原始字串快取（舊版快取檔會自動遷移） |

</details>

<details>
<summary><b>檢視專案檔案結構（2 階 Visual Studio 方案）</b></summary>

```text
MoniVCP/
├── .github/workflows/release.yml   # 三架構 CI/CD 建置與發佈流程
├── demo/                           # 封面圖與介面預覽截圖
│   ├── main.png
│   ├── settings.png
│   └── social-preview.png
├── MoniVCP/
│   ├── Properties/                 # 資源檔與發佈設定
│   ├── Resources/main.ico          # M // V 多尺寸圖示（16 ~ 256 px）
│   ├── AppSettings.cs              # 統一設定檔與快取遷移
│   ├── CapabilitiesCache.cs        # Capabilities 本機快取
│   ├── CapabilitiesParser.cs       # VCP 0x60 / 0xD6 解析器
│   ├── ControlCardForm.cs          # Bento 控制台與設定頁
│   ├── ControlCardForm.Designer.cs # Bento 控制台設計工具檔
│   ├── DDC.cs                      # 螢幕列舉與 DDC/CI 指令協調
│   ├── DDCNative.cs                # Win32 / dxva2 / DWM 原生 API
│   ├── ExpressiveControls.cs       # 削角 HUD 自繪控制項
│   ├── Form1.cs                    # 系統匣宿主與熱鍵／主題協調
│   ├── HighFpsAnimator.cs          # 按需高幀率動畫排程器
│   ├── HotkeyService.cs            # NHotkey 4.0 + 鍵盤掛鉤引擎
│   ├── Logger.cs                   # 可開關日誌記錄
│   ├── MoniVCP.csproj
│   ├── Program.cs                  # 單一實例 Mutex 進入點
│   └── ThemeManager.cs             # D1–D6 配色與系統深淺色
├── LICENSE                         # MPL-2.0 授權條款
├── MoniVCP.sln                     # Visual Studio 方案檔
└── README.md
```

</details>

---

## 開發與自動發佈

- **需求**：Windows 10 (20H1+) / 11、.NET 10 SDK、Visual Studio 2022 / 2026（開啟 `MoniVCP.sln`）

```powershell
# 本地開發建置
dotnet build MoniVCP.sln

# 發佈框架相依單檔（win-x64 / win-x86 / win-arm64）
dotnet publish MoniVCP/MoniVCP.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish/win-x64
```

**GitHub Actions（[`.github/workflows/release.yml`](.github/workflows/release.yml)）**：
- **Tag 自動發佈**：推送 `v*` tag（如 `git tag v1.0.0 && git push origin v1.0.0`）即自動建置三架構並上傳至 Releases（含 `SHA256SUMS.txt`）。
- **手動觸發**：於 **Actions → Build and Release → Run workflow** 可自由勾選 **`publish_release`** 決定是否同步發佈 Release（不勾選僅上傳 Artifacts）。

---

## 授權條款

本專案採用 **[Mozilla Public License 2.0 (MPL-2.0)](LICENSE)** 授權條款。

- 允許自由使用、修改與商業用途；若修改並公開散佈本專案原始碼檔案，須維持 MPL-2.0 授權並保留版權聲明。
- 第三方套件：[NHotkey.WindowsForms](https://github.com/thomaslevesque/NHotkey) v4.0.0（Apache-2.0 License）。

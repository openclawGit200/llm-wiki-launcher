# LLM Wiki 啟動器（C# WPF）

## 專案說明

這是 LLM-Compiled Wiki 的 Windows 安裝程式殼，負責：

1. **自動檢測依賴**：Python、Ollama、qwen3:4b 模型、Python 套件
2. **自動引導安裝**：缺少哪個就引導去哪裡下載
3. **一鍵啟動**：啟動 Gradio 服務 + 開啟瀏覽器

---

## 編譯方式

### 前置需求

- Windows 10/11
- Visual Studio 2022（含 .NET 桌面開發工作負載）
- Inno Setup 6.x（用於打包成安裝程式）

### 編譯步驟

#### 1. 用 VS2022 開啟專案

```
LlamaWikiLauncher.sln
```

#### 2. 發行 Release 版本

在 VS2022 中：
```
建置 → 發行選取設定檔 → 發布為可執行檔
目標架構：win-x64
部署模式：Framework-dependent（需要目標機器有 .NET 8）
```

或使用指令列：

```powershell
cd LlamaWikiLauncher
dotnet publish -c Release -r win-x64 --self-contained false -o bin/Release/net8.0-windows/publish
```

#### 3. 建立安裝程式（使用 Inno Setup）

```powershell
# 安裝 Inno Setup（只需做一次）
# 下載：https://jrsoftware.org/isdl.php

# 編譯安裝程式
"C:\Program Files (x86)\Inno Setup 6\ISCC.exe" setup.iss
```

產出：`Output/LlmWiki-Setup-1.0.0.exe`

---

## 安裝程式功能

| 功能 | 說明 |
|------|------|
| 自動檢測 Python | 沒有就引導去 python.org 下載 |
| 自動檢測 Ollama | 沒有就引導去 ollama.com 下載 |
| 自動啟動 Ollama 服務 | 自動啟動（如果已安裝但未運行） |
| 自動下載模型 | 一鍵下載 qwen3:4b |
| 安裝 Python 套件 | 一鍵 pip install |
| 建立開始功能表捷徑 | 支援桌面捷徑 |
| 附帶說明文件 | 安裝完後自動開啟說明 |

---

## 目錄結構

```
llm-wiki-launcher/
├── LlamaWikiLauncher/
│   ├── LlamaWikiLauncher.csproj      ← VS 專案檔
│   ├── LlamaWikiLauncher.sln        ← 方案檔（需手動建立）
│   ├── App.xaml / App.xaml.cs
│   ├── MainWindow.xaml               ← WPF 介面（深色主題）
│   ├── MainWindow.xaml.cs           ← 所有邏輯
│   └── app.ico                       ← 圖示（需自行加入）
├── setup.iss                         ← Inno Setup 安裝腳本
└── README.md
```

---

## 建立方案檔（SLN）

在 VS2022 中：
1. 開啟 `LlamaWikiLauncher.csproj`
2. VS 會自動提示建立方案檔，儲存為 `LlamaWikiLauncher.sln`
3. 或者指令：
```powershell
dotnet new sln -n LlamaWikiLauncher
dotnet sln LlamaWikiLauncher.sln add LlamaWikiLauncher/LlamaWikiLauncher.csproj
```

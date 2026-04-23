; LLM-Compiled Wiki 安裝程式 (Inno Setup Script)
; 需要 Inno Setup 6.x：https://jrsoftware.org/isinfo.php

#define MyAppName "LLM Wiki 知識庫"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Tonslight AI"
#define MyAppExeName "LlamaWikiLauncher.exe"
#define MyAppURL "https://github.com/openclawGit200/llm-wiki"

[Setup]
AppId={{8A3D4F2E-9B1C-4E5A-B6D3-7F8C0E2A4B5D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
OutputDir=.\Output
OutputBaseFilename=LlmWiki-Setup-{#MyAppVersion}
SetupIconFile=LlamaWikiLauncher\app.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "chinesesimplified"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "建立桌面捷徑"; GroupDescription: "捷徑："; Flags: unchecked
Name: "quicklaunchicon"; Description: "建立快速啟動列捷徑"; GroupDescription: "捷徑："; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode

[Files]
; 主程式
Source: "LlamaWikiLauncher\bin\Release\net8.0-windows\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; LLM Wiki Python 系統（可選：如果有含在包裡）
Source: "..\llm-wiki\*"; DestDir: "{app}\llm-wiki"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: DirExists('..\llm-wiki')

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\卸載 {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: quicklaunchicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "啟動 {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
// 檢查是否已安裝 .NET 8 Desktop Runtime
function IsDotNet8Installed: Boolean;
var
  ResultCode: Integer;
begin
  Result := Exec('dotnet', '--list-runtimes', '', SW_HIDE, ewWaitUntilTerminated, ResultCode) and (ResultCode = 0);
end;

// 安裝前檢查
function InitializeSetup: Boolean;
var
  Version: String;
  ErrorCode: Integer;
begin
  Result := True;

  if not IsDotNet8Installed then
  begin
    if MsgBox(
      '.NET 8 Desktop Runtime 未安裝。'#13#10#13#10 +
      '本程式需要 .NET 8 Desktop Runtime 才能運行。'#13#10 +
      '是否現在下載？',
      mbConfirmation, MB_YESNO) = IDYES then
    begin
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/8.0/runtime', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
      MsgBox('請在下載完成後重新執行本安裝程式。', mbInformation, MB_OK);
      Result := False;
    end
    else
      Result := False;
  end;
end;

// 顯示說明
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
  begin
    // 建立一個說明檔案
    SaveStringToFile(ExpandConstant('{app}\使用說明.txt'),
      '# LLM Wiki 知識庫 使用說明'#13#10#13#10 +
      '1. 第一次使用請執行「LLM Wiki 啟動器」'#13#10 +
      '2. 系統會自動檢查並引導安裝所需元件'#13#10 +
      '3. Ollama 需在 Windows 安裝後另外下載模型'#13#10 +
      '4. 啟動後請開啟：http://localhost:7860'#13#10 +
      '5. 詳細說明：https://github.com/openclawGit200/llm-wiki',
      False);
  end;
end;

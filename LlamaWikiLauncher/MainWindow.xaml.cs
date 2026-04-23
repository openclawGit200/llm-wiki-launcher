using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace LlamaWikiLauncher;

public partial class MainWindow : Window
{
    private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private string _wikiPath = "";
    private bool _isInstalling = false;

    public MainWindow()
    {
        InitializeComponent();
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // 嘗試自動找到 llm-wiki 資料夾
        var possiblePaths = new[] {
            AppDomain.CurrentDomain.BaseDirectory,
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."),
            @"C:\llm-wiki",
            @"C:\Program Files\LlamaWiki",
            @"C:\Program Files (x86)\LlamaWiki",
        };

        foreach (var p in possiblePaths)
        {
            var resolved = Path.GetFullPath(p);
            if (File.Exists(Path.Combine(resolved, "frontend", "app.py")) ||
                File.Exists(Path.Combine(resolved, "config.py")))
            {
                _wikiPath = resolved;
                break;
            }
        }

        if (string.IsNullOrEmpty(_wikiPath))
            _wikiPath = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));

        Log($"LLM Wiki 路徑：{_wikiPath}");
        Log("");
        await CheckAllAsync();
    }

    // ============================================================
    // 依賴檢查
    // ============================================================

    private async Task CheckAllAsync()
    {
        if (_isInstalling) return;
        await Task.WhenAll(
            CheckPythonAsync(),
            CheckOllamaAsync(),
            CheckModelAsync(),
            Task.Run(CheckPackages)
        );
        UpdateLaunchButton();
    }

    private async Task CheckPythonAsync()
    {
        var (found, version) = await GetPythonInfoAsync();
        await Dispatcher.InvokeAsync(() =>
        {
            if (found)
            {
                SetOK(PyCircle, PyLabel, $"Python {version}");
                PyBtn.Visibility = Visibility.Collapsed;
            }
            else
            {
                SetFAIL(PyCircle, PyLabel, "Python 未安裝");
                PyBtn.Visibility = Visibility.Visible;
            }
        });
    }

    private async Task CheckOllamaAsync()
    {
        bool running = await IsOllamaRunningAsync();
        bool installed = IsOllamaInstalled();

        await Dispatcher.InvokeAsync(() =>
        {
            if (running)
            {
                SetOK(OllamaCircle, OllamaLabel, "Ollama 服務運行中");
                OllamaBtn.Visibility = Visibility.Collapsed;
            }
            else if (installed)
            {
                SetWAIT(OllamaCircle, OllamaLabel, "Ollama 未運行");
                OllamaBtn.Content = "啟動";
                OllamaBtn.Visibility = Visibility.Visible;
            }
            else
            {
                SetFAIL(OllamaCircle, OllamaLabel, "Ollama 未安裝");
                OllamaBtn.Content = "下載";
                OllamaBtn.Visibility = Visibility.Visible;
            }
        });
    }

    private async Task CheckModelAsync()
    {
        try
        {
            var resp = await _http.GetStringAsync("http://localhost:11434/api/tags");
            var doc = JsonDocument.Parse(resp);
            var models = doc.RootElement.GetProperty("models");
            bool found = models.EnumerateArray().Any(m =>
                m.GetProperty("name").GetString()?.StartsWith("qwen3") ?? false);

            await Dispatcher.InvokeAsync(() =>
            {
                if (found)
                    SetOK(ModelCircle, ModelLabel, "qwen3:4b 模型已就緒");
                else
                {
                    SetWAIT(ModelCircle, ModelLabel, "qwen3:4b 模型未下載");
                    ModelBtn.Visibility = Visibility.Visible;
                }
            });
        }
        catch
        {
            await Dispatcher.InvokeAsync(() =>
            {
                SetFAIL(ModelCircle, ModelLabel, "qwen3:4b 模型（無法連線 Ollama）");
                ModelBtn.Visibility = Visibility.Collapsed;
            });
        }
    }

    private void CheckPackages()
    {
        try
        {
            var result = RunSync("pip", "show pymupdf docx gradio");
            var installed = result.exitCode == 0;
            Dispatcher.Invoke(() =>
            {
                if (installed)
                {
                    SetOK(PkgCircle, PkgLabel, "Python 套件已就緒");
                    PkgBtn.Visibility = Visibility.Collapsed;
                }
                else
                {
                    SetWAIT(PkgCircle, PkgLabel, "缺少必要套件");
                    PkgBtn.Visibility = Visibility.Visible;
                }
            });
        }
        catch
        {
            Dispatcher.Invoke(() =>
            {
                SetFAIL(PkgCircle, PkgLabel, "Python 套件檢查失敗");
                PkgBtn.Visibility = Visibility.Visible;
            });
        }
    }

    // ============================================================
    // 安裝動作
    // ============================================================

    private void InstallPython_Click(object sender, RoutedEventArgs e)
    {
        _isInstalling = true;
        Log("[Python] 正在打開下載頁面...");
        OpenUrl("https://www.python.org/downloads/");
        MessageBox.Show(
            "請在下載頁面選擇 Python 3.11 或 3.12 安裝。\n\n安裝完成後，請重新執行本程式。",
            "Python 安裝指引", MessageBoxButton.OK, MessageBoxImage.Information);
        _isInstalling = false;
    }

    private async void StartOllama_Click(object sender, RoutedEventArgs e)
    {
        if (!IsOllamaInstalled())
        {
            _isInstalling = true;
            Log("[Ollama] 正在打開下載頁面...");
            OpenUrl("https://ollama.com/download/windows");
            MessageBox.Show(
                "請下載並安裝 Ollama for Windows。\n\n安裝完成後，重新執行本程式。",
                "Ollama 安裝指引", MessageBoxButton.OK, MessageBoxImage.Information);
            _isInstalling = false;
            return;
        }

        _isInstalling = true;
        SetWAIT(OllamaCircle, OllamaLabel, "啟動 Ollama 服務中...");
        OllamaBtn.IsEnabled = false;
        Log("[Ollama] 啟動服務...");

        try
        {
            RunAsync("cmd", "/c sc start Ollama");
            await Task.Delay(3000);
            bool ok = await IsOllamaRunningAsync();
            if (ok)
            {
                SetOK(OllamaCircle, OllamaLabel, "Ollama 服務運行中");
                OllamaBtn.Visibility = Visibility.Collapsed;
                Log("[Ollama] ✅ 啟動成功");
                await CheckModelAsync();
            }
            else
            {
                SetFAIL(OllamaCircle, OllamaLabel, "啟動失敗，請手動執行 ollama serve");
                Log("[Ollama] ❌ 啟動失敗");
            }
        }
        finally
        {
            OllamaBtn.IsEnabled = true;
            _isInstalling = false;
            UpdateLaunchButton();
        }
    }

    private async void DownloadModel_Click(object sender, RoutedEventArgs e)
    {
        _isInstalling = true;
        ModelBtn.IsEnabled = false;
        SetWAIT(ModelCircle, ModelLabel, "下載模型（首次約需 5 分鐘）...");
        Log("[模型] 開始下載 qwen3:4b，請稍候...");
        Log("[模型] 這需要網路，下載期間請保持網路連線");
        ModelLabel.Text = "qwen3:4b 下載中...";

        try
        {
            var tcs = new TaskCompletionSource<bool>();
            var proc = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "cmd",
                    Arguments = "/c ollama pull qwen3:4b",
                    UseShellExecute = false,
                    CreateNoWindow = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                },
                EnableRaisingEvents = true
            };

            proc.OutputDataReceived += (_, ev) =>
            {
                if (!string.IsNullOrWhiteSpace(ev.Data))
                    Dispatcher.Invoke(() => Log($"[ollama] {ev.Data}"));
            };
            proc.ErrorDataReceived += (_, ev) =>
            {
                if (!string.IsNullOrWhiteSpace(ev.Data))
                    Dispatcher.Invoke(() => Log($"[ollama] {ev.Data}"));
            };
            proc.Exited += (_, _) => tcs.TrySetResult(proc.ExitCode == 0);

            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            // 同時監控下載進度
            _ = Task.Run(async () =>
            {
                while (!tcs.Task.IsCompleted)
                {
                    try
                    {
                        var resp = await _http.GetStringAsync("http://localhost:11434/api/tags");
                        var doc = JsonDocument.Parse(resp);
                        var models = doc.RootElement.GetProperty("models");
                        bool found = models.EnumerateArray().Any(m =>
                            m.GetProperty("name").GetString()?.StartsWith("qwen3") ?? false);
                        if (found)
                        {
                            Dispatcher.Invoke(() =>
                            {
                                SetOK(ModelCircle, ModelLabel, "qwen3:4b 模型已就緒");
                                ModelBtn.Visibility = Visibility.Collapsed;
                            });
                            break;
                        }
                    }
                    catch { }
                    await Task.Delay(10000);
                }
            });

            bool success = await tcs.Task;
            if (success)
            {
                Dispatcher.Invoke(() =>
                {
                    SetOK(ModelCircle, ModelLabel, "qwen3:4b 模型已就緒");
                    ModelBtn.Visibility = Visibility.Collapsed;
                });
                Log("[模型] ✅ 下載完成");
            }
        }
        catch (Exception ex)
        {
            SetFAIL(ModelCircle, ModelLabel, $"下載失敗：{ex.Message}");
            Log($"[模型] ❌ 錯誤：{ex.Message}");
        }
        finally
        {
            ModelBtn.IsEnabled = true;
            _isInstalling = false;
            UpdateLaunchButton();
        }
    }

    private async void InstallPackages_Click(object sender, RoutedEventArgs e)
    {
        _isInstalling = true;
        PkgBtn.IsEnabled = false;
        SetWAIT(PkgCircle, PkgLabel, "安裝 Python 套件中...");
        Log("[套件] 安裝中（pymupdf, python-docx, gradio）...");

        try
        {
            var (code, outp, err) = await RunAsyncWithOutput("pip", "install pymupdf python-docx gradio");
            if (code == 0)
            {
                SetOK(PkgCircle, PkgLabel, "Python 套件已就緒");
                PkgBtn.Visibility = Visibility.Collapsed;
                Log("[套件] ✅ 安裝完成");
            }
            else
            {
                SetFAIL(PkgCircle, PkgLabel, $"安裝失敗");
                Log($"[套件] ❌ 錯誤：{err}");
            }
        }
        finally
        {
            PkgBtn.IsEnabled = true;
            _isInstalling = false;
            UpdateLaunchButton();
        }
    }

    // ============================================================
    // 啟動
    // ============================================================

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        LaunchBtn.IsEnabled = false;
        Log("");
        Log("========================================");
        Log("[系統] 啟動 LLM Wiki...");
        Log("[系統] 完成後請開啟瀏覽器：http://localhost:7860");
        Log("========================================");
        Log("");

        try
        {
            var appPy = Path.Combine(_wikiPath, "frontend", "app.py");
            if (!File.Exists(appPy))
            {
                MessageBox.Show($"找不到 app.py：\n{appPy}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
                LaunchBtn.IsEnabled = true;
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "python",
                Arguments = $"\"{appPy}\"",
                WorkingDirectory = _wikiPath,
                UseShellExecute = false,
                CreateNoWindow = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            var proc = Process.Start(psi);
            Log($"[系統] 進程已啟動 PID：{proc?.Id}");
            await Task.Delay(2000);

            try { Process.Start("cmd", "/c start http://localhost:7860"); }
            catch { }

            MessageBox.Show(
                "LLM Wiki 已啟動！\n\n請在瀏覽器中開啟：\nhttp://localhost:7860\n\n關閉本視窗不會停止服務，請在系統匣或工作管理員中結束 Python 進程。",
                "啟動完成", MessageBoxButton.OK, MessageBoxImage.Information);

            Close();
        }
        catch (Exception ex)
        {
            Log($"[系統] ❌ 啟動失敗：{ex.Message}");
            MessageBox.Show($"啟動失敗：\n{ex.Message}", "錯誤", MessageBoxButton.OK, MessageBoxImage.Error);
            LaunchBtn.IsEnabled = true;
        }
    }

    private async void RefreshAll_Click(object sender, RoutedEventArgs e)
    {
        await CheckAllAsync();
    }

    // ============================================================
    // Helper
    // ============================================================

    private void UpdateLaunchButton()
    {
        if (_isInstalling) { LaunchBtn.IsEnabled = false; return; }

        bool pythonOK = PyLabel.Text.Contains("Python");
        bool ollamaOK = OllamaLabel.Text.Contains("運行中");
        bool modelOK = ModelLabel.Text.Contains("已就緒") || ModelLabel.Text.Contains("已就緒");
        bool pkgOK = PkgLabel.Text.Contains("已就緒");

        LaunchBtn.IsEnabled = pythonOK && ollamaOK && pkgOK;

        if (!pythonOK)
            Log("[檢查] ❌ Python 未就緒");
        if (!ollamaOK)
            Log("[檢查] ❌ Ollama 未就緒");
        if (!pkgOK)
            Log("[檢查] ❌ Python 套件未就緒");
    }

    private void SetOK(Ellipse circle, TextBlock label, string text)
    {
        circle.Style = (Style)FindResource("StatusOK");
        label.Text = text;
        label.Foreground = new SolidColorBrush(Color.FromRgb(76, 175, 80));
    }

    private void SetFAIL(Ellipse circle, TextBlock label, string text)
    {
        circle.Style = (Style)FindResource("StatusFAIL");
        label.Text = text;
        label.Foreground = new SolidColorBrush(Color.FromRgb(233, 69, 96));
    }

    private void SetWAIT(Ellipse circle, TextBlock label, string text)
    {
        circle.Style = (Style)FindResource("StatusWAIT");
        label.Text = text;
        label.Foreground = new SolidColorBrush(Color.FromRgb(204, 204, 204));
    }

    private void Log(string msg)
    {
        Dispatcher.Invoke(() =>
        {
            LogText.Text += msg + "\n";
            LogScroller.ScrollToEnd();
        });
    }

    // ============================================================
    // Python / Ollama 偵測
    // ============================================================

    private async Task<(bool found, string version)> GetPythonInfoAsync()
    {
        try
        {
            var (code, outp, _) = await RunAsyncWithOutput("python", "--version");
            if (code == 0)
            {
                var ver = outp.Trim().Replace("Python ", "");
                return (true, ver);
            }
        }
        catch { }
        return (false, "");
    }

    private bool IsOllamaInstalled()
    {
        var paths = new[] {
            @"C:\Program Files\Ollama\ollama.exe",
            @"C:\Program Files (x86)\Ollama\ollama.exe",
        };
        return paths.Any(File.Exists) ||
               RunSync("where", "ollama").exitCode == 0;
    }

    private async Task<bool> IsOllamaRunningAsync()
    {
        try
        {
            var resp = await _http.GetAsync("http://localhost:11434/");
            return resp.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    // ============================================================
    // Process Helpers
    // ============================================================

    private void RunAsync(string fileName, string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        Process.Start(psi);
    }

    private (int exitCode, string stdout, string stderr) RunSync(string fileName, string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var proc = Process.Start(psi);
        var stdout = proc!.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();
        proc.WaitForExit(30000);
        return (proc.ExitCode, stdout, stderr);
    }

    private async Task<(int exitCode, string stdout, string stderr)> RunAsyncWithOutput(string fileName, string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        var proc = Process.Start(psi)!;
        var stdout = await proc.StandardOutput.ReadToEndAsync();
        var stderr = await proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();
        return (proc.ExitCode, stdout, stderr);
    }

    private void OpenUrl(string url)
    {
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }
}

using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.ComponentModel;
using System.Windows.Media.Imaging;

namespace ClipboardTool
{
    public partial class MainWindow : Window
    {
        private ObservableCollection<ClipItem> clipHistory;
        private ClipboardMonitor clipboardMonitor;
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int VK_ESCAPE = 0x1B;
        private LowLevelKeyboardProc keyboardProc;
        private IntPtr keyboardHookId = IntPtr.Zero;

        public MainWindow()
        {
            InitializeComponent();
            ApplyTheme();
            clipHistory = new ObservableCollection<ClipItem>();
            ClipHistoryList.ItemsSource = clipHistory;
            clipboardMonitor = new ClipboardMonitor(clipHistory);
        }

        private void WindowLoaded(object sender, RoutedEventArgs e)
        {
            // 注册全局快捷键
            keyboardProc = HookCallback;
            keyboardHookId = SetHook(keyboardProc);
            
            // 设置窗口位置
            this.Left = SystemParameters.WorkArea.Width - this.Width - 10;
            this.Top = SystemParameters.WorkArea.Height - this.Height - 10;
        }

        // 应用深色或浅色主题
        private void ApplyTheme()
        {
            try
            {
                // 检查 Windows 是否使用深色模式
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    var value = key?.GetValue("AppsUseLightTheme");
                    if (value is int i && i == 0)
                    {
                        // 深色模式
                        this.Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(32, 32, 32));
                        // 更新其他深色主题样式
                    }
                }
            }
            catch
            {
                // 如果无法检测主题，则使用默认浅色主题
            }
        }

        // 窗口拖动实现
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            this.DragMove();
        }

        // 双击复制功能
        private void ClipHistoryList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (ClipHistoryList.SelectedItem is ClipItem item)
            {
                try
                {
                    if (item.IsImage && item.Image != null)
                    {
                        Clipboard.SetImage((BitmapSource)item.Image);
                    }
                    else
                    {
                        Clipboard.SetText(item.Content);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"复制失败: {ex.Message}");
                }
            }
        }

        // 全局快捷键处理
        private IntPtr SetHook(LowLevelKeyboardProc proc)
        {
            using (var curProcess = System.Diagnostics.Process.GetCurrentProcess())
            using (var curModule = curProcess.MainModule)
            {
                return SetWindowsHookEx(WH_KEYBOARD_LL, proc,
                    GetModuleHandle(curModule.ModuleName), 0);
            }
        }

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                int vkCode = Marshal.ReadInt32(lParam);
                
                // Ctrl+Shift+V 显示/隐藏窗口
                if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
                {
                    if (Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift))
                    {
                        if (vkCode == (int)Key.V)
                        {
                            if (this.Visibility == Visibility.Visible)
                            {
                                this.Hide();
                            }
                            else
                            {
                                this.Show();
                                this.Activate();
                            }
                            return (IntPtr)1; // 处理该消息，不传递给其他应用程序
                        }
                    }
                }
                
                // Esc 隐藏窗口
                if (vkCode == VK_ESCAPE && this.Visibility == Visibility.Visible)
                {
                    this.Hide();
                    return (IntPtr)1;
                }
            }
            
            return CallNextHookEx(keyboardHookId, nCode, wParam, lParam);
        }

        // Win32 API 导入
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook,
            LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        // 窗口关闭时卸载钩子
        protected override void OnClosed(EventArgs e)
        {
            clipboardMonitor.Stop();
            UnhookWindowsHookEx(keyboardHookId);
            base.OnClosed(e);
        }
        
        // 置顶开关按钮点击事件
        private void ToggleTopmost(object sender, RoutedEventArgs e)
        {
            this.Topmost = !this.Topmost;
            // 可以在这里添加视觉反馈，比如改变图标状态
        }
        
        // 关闭/隐藏按钮点击事件
        private void HideWindow(object sender, RoutedEventArgs e)
        {
            this.Hide();
        }
        
        // 清空历史按钮点击事件
        private void ClearHistory_Click(object sender, RoutedEventArgs e)
        {
            clipHistory.Clear();
        }
    }
}
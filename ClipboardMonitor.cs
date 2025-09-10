using System;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.IO;
using System.Security.Cryptography;

namespace ClipboardTool
{
    public class ClipboardMonitor
    {
        private ObservableCollection<ClipItem> clipHistory;
        private bool isMonitoring = false;
        private Timer pollTimer;
        private string lastClipboardContent = "";
        private string lastClipboardImageHash = "";
        private const int MAX_HISTORY = 50;
        
        // Win32 API 导入
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AddClipboardFormatListener(IntPtr hwnd);
        
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        
        public ClipboardMonitor(ObservableCollection<ClipItem> clipHistory)
        {
            this.clipHistory = clipHistory;
            Start();
        }
        
        public void Start()
        {
            isMonitoring = true;
            
            // 尝试使用 Win32 API 监听剪贴板
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero && AddClipboardFormatListener(hwnd))
            {
                // 成功注册 Win32 监听器
                // 注意：在实际应用中，需要处理 WM_CLIPBOARDUPDATE 消息
                // 这里我们降级到轮询以简化实现
                StartPolling();
            }
            else
            {
                // 降级到轮询
                StartPolling();
            }
        }
        
        private void StartPolling()
        {
            pollTimer = new Timer(CheckClipboard, null, 0, 500); // 每500ms检查一次
        }
        
        private void CheckClipboard(object state)
        {
            if (!isMonitoring) return;
            
            try
            {
                // 在UI线程上检查剪贴板
                Application.Current.Dispatcher.Invoke(() =>
                {
                    // 检查是否有图像
                    if (Clipboard.ContainsImage())
                    {
                        BitmapSource image = Clipboard.GetImage();
                        
                        if (image != null)
                        {
                            // 计算图像哈希以避免重复
                            string imageHash = GetImageHash(image);
                            
                            // 只有当图像不同时才添加
                            if (imageHash != lastClipboardImageHash)
                            {
                                lastClipboardImageHash = imageHash;
                                
                                // 创建缩略图
                                BitmapSource thumbnail = CreateThumbnail(image, 240);
                                
                                // 添加到历史记录
                                clipHistory.Insert(0, new ClipItem { Image = thumbnail, IsImage = true, Timestamp = DateTime.Now });
                                
                                // 保持最多50条记录
                                if (clipHistory.Count > MAX_HISTORY)
                                {
                                    clipHistory.RemoveAt(clipHistory.Count - 1);
                                }
                                
                                return; // 图像已处理，无需检查文本
                            }
                        }
                    }
                    
                    // 检查是否有文本
                    if (Clipboard.ContainsText())
                    {
                        string content = Clipboard.GetText();
                        
                        // 过滤空值和重复项
                        if (!string.IsNullOrEmpty(content) && content != lastClipboardContent)
                        {
                            lastClipboardContent = content;
                            
                            // 添加到历史记录
                            clipHistory.Insert(0, new ClipItem { Content = content, IsImage = false, Timestamp = DateTime.Now });
                            
                            // 保持最多50条记录
                            if (clipHistory.Count > MAX_HISTORY)
                            {
                                clipHistory.RemoveAt(clipHistory.Count - 1);
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                // 忽略剪贴板访问异常
                System.Diagnostics.Debug.WriteLine($"剪贴板访问错误: {ex.Message}");
            }
        }
        
        // 创建缩略图
        private BitmapSource CreateThumbnail(BitmapSource source, int maxWidth)
        {
            if (source == null) return null;
            
            double scale = Math.Min((double)maxWidth / source.Width, 1.0);
            int width = (int)(source.Width * scale);
            int height = (int)(source.Height * scale);
            
            // 使用 TransformedBitmap 创建缩略图
            var transform = new ScaleTransform(scale, scale);
            var thumbnail = new TransformedBitmap(source, transform);
            
            // 冻结图像以提高性能
            thumbnail.Freeze();
            
            return thumbnail;
        }
        
        // 计算图像哈希值用于去重
        private string GetImageHash(BitmapSource image)
        {
            try
            {
                // 将图像转换为字节数组
                byte[] pixels = new byte[image.PixelWidth * image.PixelHeight * 4];
                image.CopyPixels(pixels, image.PixelWidth * 4, 0);
                
                // 计算MD5哈希
                using (var md5 = MD5.Create())
                {
                    byte[] hash = md5.ComputeHash(pixels);
                    return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                }
            }
            catch
            {
                // 如果无法计算哈希，返回空字符串
                return "";
            }
        }
        
        public void Stop()
        {
            isMonitoring = false;
            pollTimer?.Dispose();
            
            // 移除 Win32 剪贴板监听器
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd != IntPtr.Zero)
            {
                RemoveClipboardFormatListener(hwnd);
            }
        }
    }
}
using System;
using System.ComponentModel;
using System.Windows.Media;

namespace ClipboardTool
{
    public class ClipItem : INotifyPropertyChanged
    {
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
        public ImageSource Image { get; set; }
        public bool IsImage { get; set; }
        
        // 用于在列表中显示的属性
        public string DisplayText
        {
            get
            {
                if (IsImage)
                {
                    return "📷 图片";
                }
                
                string text = Content;
                if (text.Length > 50)
                {
                    text = text.Substring(0, 50) + "...";
                }
                return text;
            }
        }
        
        // 用于在列表中显示的时间戳
        public string DisplayTime
        {
            get
            {
                return Timestamp.ToString("HH:mm:ss");
            }
        }
        
        public event PropertyChangedEventHandler PropertyChanged;
        
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
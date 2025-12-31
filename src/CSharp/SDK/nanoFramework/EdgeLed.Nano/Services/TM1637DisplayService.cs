// NeuCharBox Edge LED - .NET nanoFramework 版本
// TM1637 四位数码管显示服务

using System;
using System.Device.Gpio;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace EdgeLed.Nano.Services
{
    /// <summary>
    /// TM1637 四位数码管显示服务（适用于 .NET nanoFramework）
    /// TM1637 是一款常用的数码管驱动芯片，使用双线协议通信
    /// </summary>
    public class TM1637DisplayService : IDisposable
    {
        private readonly int _clockPin;
        private readonly int _dataPin;
        private readonly GpioController _gpio;
        
        // 数字到七段显示的映射表 (0-9, A-F)
        private readonly byte[] _digitToSegment = new byte[]
        {
            0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f, // 0-9
            0x77, 0x7c, 0x39, 0x5e, 0x79, 0x71 // A-F
        };

        // TM1637 命令常量
        private const byte ADDR_AUTO = 0x40;    // 自动地址增加
        private const byte ADDR_FIXED = 0x44;   // 固定地址
        private const byte STARTADDR = 0xc0;    // 起始地址
        
        private byte _brightness = 0x8f;        // 亮度设置 (0x88-0x8f)
        private readonly byte[] _currentSegments = new byte[4];  // 当前显示的段码

        /// <summary>
        /// 默认时钟引脚（ESP32 GPIO 4）
        /// </summary>
        public const int DefaultClockPin = 4;

        /// <summary>
        /// 默认数据引脚（ESP32 GPIO 5）
        /// </summary>
        public const int DefaultDataPin = 5;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="clockPin">时钟引脚 (CLK)</param>
        /// <param name="dataPin">数据引脚 (DIO)</param>
        public TM1637DisplayService(int clockPin = DefaultClockPin, int dataPin = DefaultDataPin)
        {
            _clockPin = clockPin;
            _dataPin = dataPin;
            _gpio = new GpioController();

            // 初始化 GPIO 引脚
            _gpio.OpenPin(_clockPin, PinMode.Output);
            _gpio.OpenPin(_dataPin, PinMode.Output);

            Debug.WriteLine($"TM1637 初始化完成 - CLK: GPIO{_clockPin}, DIO: GPIO{_dataPin}");

            // 初始化时清空显示
            Clear();
        }

        /// <summary>
        /// 设置亮度 (0-7)
        /// </summary>
        /// <param name="brightness">亮度级别 (0-7)</param>
        public void SetBrightness(int brightness)
        {
            if (brightness < 0) brightness = 0;
            if (brightness > 7) brightness = 7;
            _brightness = (byte)(0x88 | brightness);
            
            // 重新显示以应用新亮度
            WriteSegments(_currentSegments, false);
        }

        /// <summary>
        /// 获取当前显示内容的字符串表示
        /// </summary>
        public string GetCurrentDisplay()
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                sb.Append(SegmentToChar(_currentSegments[i]));
            }
            return sb.ToString();
        }

        /// <summary>
        /// 获取当前段码数组
        /// </summary>
        public byte[] GetCurrentSegments()
        {
            byte[] copy = new byte[4];
            Array.Copy(_currentSegments, copy, 4);
            return copy;
        }

        /// <summary>
        /// 显示文本（支持 0-9, A-F）
        /// </summary>
        /// <param name="text">要显示的文本</param>
        public void Show(string text)
        {
            Debug.WriteLine($"显示文本: {text}");
            byte[] segments = new byte[4];
            int len = text.Length < 4 ? text.Length : 4;
            
            for (int i = 0; i < len; i++)
            {
                segments[i] = CharToSegment(text[i]);
            }
            
            WriteSegments(segments, false);
        }

        /// <summary>
        /// 显示数字
        /// </summary>
        /// <param name="number">要显示的数字 (-999 到 9999)</param>
        public void DisplayNumber(int number)
        {
            Debug.WriteLine($"显示数字: {number}");
            
            // 限制范围
            number = number < -999 ? -999 : (number > 9999 ? 9999 : number);

            byte[] segments = new byte[4];
            bool isNegative = number < 0;
            number = isNegative ? -number : number;

            // 转换数字为字符串
            string numStr = number.ToString();
            int numDigits = numStr.Length;

            if (isNegative && numDigits < 4)
            {
                // 右对齐，预留负号位置
                int startPos = 4 - numDigits - 1;
                segments[startPos] = 0x40; // 负号段码

                for (int i = 0; i < numDigits; i++)
                {
                    int digit = numStr[i] - '0';
                    segments[startPos + 1 + i] = _digitToSegment[digit];
                }
            }
            else
            {
                // 右对齐
                int startPos = 4 - numDigits;
                for (int i = 0; i < numDigits; i++)
                {
                    int digit = numStr[i] - '0';
                    segments[startPos + i] = _digitToSegment[digit];
                }
            }

            WriteSegments(segments, false);
        }

        /// <summary>
        /// 显示十六进制值
        /// </summary>
        /// <param name="value">十六进制值 (0-FFFF)</param>
        public void ShowHex(int value)
        {
            Debug.WriteLine($"显示十六进制: {value:X4}");
            
            if (value < 0) value = 0;
            if (value > 0xFFFF) value = 0xFFFF;

            byte[] segments = new byte[4];
            for (int i = 3; i >= 0; i--)
            {
                segments[i] = _digitToSegment[value & 0x0F];
                value >>= 4;
            }
            
            WriteSegments(segments, false);
        }

        /// <summary>
        /// 显示时间
        /// </summary>
        /// <param name="hours">小时 (0-23)</param>
        /// <param name="minutes">分钟 (0-59)</param>
        /// <param name="showColon">是否显示冒号</param>
        public void ShowTime(int hours, int minutes, bool showColon = true)
        {
            Debug.WriteLine($"显示时间: {hours:D2}:{minutes:D2}");
            
            hours = hours < 0 ? 0 : (hours > 23 ? 23 : hours);
            minutes = minutes < 0 ? 0 : (minutes > 59 ? 59 : minutes);

            byte[] segments = new byte[4];
            segments[0] = _digitToSegment[hours / 10];
            segments[1] = _digitToSegment[hours % 10];
            segments[2] = _digitToSegment[minutes / 10];
            segments[3] = _digitToSegment[minutes % 10];
            
            // 在第二位添加冒号（segment 最高位）
            if (showColon)
            {
                segments[1] |= 0x80;
            }
            
            WriteSegments(segments, false);
        }

        /// <summary>
        /// 显示温度
        /// </summary>
        /// <param name="temperature">温度值</param>
        public void DisplayTemperature(double temperature)
        {
            Debug.WriteLine($"显示温度: {temperature}°C");
            
            int temp = (int)(temperature * 10);
            temp = temp < -999 ? -999 : (temp > 999 ? 999 : temp);

            byte[] segments = new byte[4];
            bool negative = temp < 0;
            temp = negative ? -temp : temp;

            // 显示格式：XX.X 或 -X.X
            segments[3] = _digitToSegment[temp % 10];
            temp /= 10;
            segments[2] = (byte)(_digitToSegment[temp % 10] | 0x80); // 添加小数点
            temp /= 10;

            if (negative)
            {
                segments[1] = _digitToSegment[temp % 10];
                segments[0] = 0x40; // 负号
            }
            else
            {
                segments[1] = temp > 0 ? _digitToSegment[temp % 10] : (byte)0x00;
                segments[0] = temp > 9 ? _digitToSegment[temp / 10] : (byte)0x00;
            }

            WriteSegments(segments, false);
        }

        /// <summary>
        /// 清空显示
        /// </summary>
        public void Clear()
        {
            Debug.WriteLine("清空显示");
            WriteSegments(new byte[4], false);
        }

        /// <summary>
        /// 滚动显示文本
        /// </summary>
        /// <param name="text">要滚动显示的文本</param>
        /// <param name="delayMs">每帧延迟（毫秒）</param>
        public void ScrollText(string text, int delayMs = 300)
        {
            // 在文本前后添加空格
            string paddedText = "    " + text + "    ";
            
            for (int i = 0; i <= paddedText.Length - 4; i++)
            {
                Show(paddedText.Substring(i, 4));
                Thread.Sleep(delayMs);
            }
        }

        /// <summary>
        /// 倒计时显示
        /// </summary>
        /// <param name="seconds">倒计时秒数</param>
        public void Countdown(int seconds)
        {
            for (int i = seconds; i >= 0; i--)
            {
                DisplayNumber(i);
                Thread.Sleep(1000);
            }
            
            // 闪烁 "0000" 表示结束
            for (int j = 0; j < 3; j++)
            {
                DisplayNumber(0);
                Thread.Sleep(300);
                Clear();
                Thread.Sleep(300);
            }
        }

        #region 私有方法

        /// <summary>
        /// 段码转字符
        /// </summary>
        private char SegmentToChar(byte segment)
        {
            // 忽略小数点位
            byte seg = (byte)(segment & 0x7F);
            
            for (int i = 0; i < _digitToSegment.Length; i++)
            {
                if (_digitToSegment[i] == seg)
                {
                    return i < 10 ? (char)('0' + i) : (char)('A' + (i - 10));
                }
            }

            if (seg == 0x40) return '-';
            if (seg == 0x00) return ' ';
            return '?';
        }

        /// <summary>
        /// 字符转段码
        /// </summary>
        private byte CharToSegment(char c)
        {
            if (c >= '0' && c <= '9')
                return _digitToSegment[c - '0'];
            if (c >= 'A' && c <= 'F')
                return _digitToSegment[10 + (c - 'A')];
            if (c >= 'a' && c <= 'f')
                return _digitToSegment[10 + (c - 'a')];
            if (c == '-')
                return 0x40;
            return 0x00;
        }

        /// <summary>
        /// 写入段码到显示器
        /// </summary>
        private void WriteSegments(byte[] segments, bool showColon)
        {
            // 保存当前段码
            Array.Copy(segments, _currentSegments, 4);

            // 发送数据模式命令
            Start();
            WriteByte(ADDR_AUTO);
            Stop();

            // 发送起始地址和数据
            Start();
            WriteByte(STARTADDR);

            foreach (byte segment in segments)
            {
                WriteByte(segment);
            }

            Stop();

            // 发送显示控制命令
            Start();
            WriteByte(_brightness);
            Stop();
        }

        /// <summary>
        /// 发送起始信号
        /// </summary>
        private void Start()
        {
            _gpio.Write(_dataPin, PinValue.High);
            _gpio.Write(_clockPin, PinValue.High);
            DelayMicroseconds(2);
            _gpio.Write(_dataPin, PinValue.Low);
            DelayMicroseconds(2);
            _gpio.Write(_clockPin, PinValue.Low);
            DelayMicroseconds(2);
        }

        /// <summary>
        /// 发送停止信号
        /// </summary>
        private void Stop()
        {
            _gpio.Write(_clockPin, PinValue.Low);
            DelayMicroseconds(2);
            _gpio.Write(_dataPin, PinValue.Low);
            DelayMicroseconds(2);
            _gpio.Write(_clockPin, PinValue.High);
            DelayMicroseconds(2);
            _gpio.Write(_dataPin, PinValue.High);
            DelayMicroseconds(2);
        }

        /// <summary>
        /// 写入一个字节
        /// </summary>
        private void WriteByte(byte data)
        {
            for (int i = 0; i < 8; i++)
            {
                _gpio.Write(_clockPin, PinValue.Low);
                DelayMicroseconds(2);
                
                if ((data & 0x01) == 0x01)
                    _gpio.Write(_dataPin, PinValue.High);
                else
                    _gpio.Write(_dataPin, PinValue.Low);
                
                data >>= 1;
                DelayMicroseconds(2);
                _gpio.Write(_clockPin, PinValue.High);
                DelayMicroseconds(2);
            }

            // 等待 ACK
            _gpio.Write(_clockPin, PinValue.Low);
            _gpio.Write(_dataPin, PinValue.High);
            DelayMicroseconds(2);
            _gpio.Write(_clockPin, PinValue.High);
            DelayMicroseconds(2);
            _gpio.Write(_clockPin, PinValue.Low);
            DelayMicroseconds(2);
        }

        /// <summary>
        /// 微秒级延迟（近似）
        /// </summary>
        private void DelayMicroseconds(int us)
        {
            // nanoFramework 的 Thread.Sleep 最小单位是毫秒
            // 对于微秒级延迟，我们使用空循环
            // 这个值需要根据实际 CPU 频率调整
            int iterations = us * 10;
            for (int i = 0; i < iterations; i++)
            {
                // 空循环
            }
        }

        #endregion

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                Clear();
                _gpio.ClosePin(_clockPin);
                _gpio.ClosePin(_dataPin);
                _gpio.Dispose();
                Debug.WriteLine("TM1637 资源已释放");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"释放 TM1637 资源时出错: {ex.Message}");
            }
        }
    }
}

// NeuCharBox Edge Lamp - .NET nanoFramework 版本
// GPIO 服务 - 用于管理 GPIO 引脚

using System;
using System.Device.Gpio;
using System.Diagnostics;

namespace EdgeLamp.Nano.Services
{
    /// <summary>
    /// GPIO 共享服务（适用于 .NET nanoFramework）
    /// 提供统一的 GPIO 控制器管理和引脚操作
    /// </summary>
    public class GpioService : IDisposable
    {
        private GpioController _gpioController;
        private readonly object _lockObject = new object();
        
        // 使用简单数组跟踪打开的引脚（nanoFramework 不支持 ConcurrentDictionary）
        private const int MaxPins = 50;
        private readonly bool[] _openPins = new bool[MaxPins];

        /// <summary>
        /// 构造函数 - 初始化 GPIO 控制器
        /// </summary>
        public GpioService()
        {
            InitializeController();
        }

        /// <summary>
        /// 初始化 GPIO 控制器
        /// </summary>
        private void InitializeController()
        {
            lock (_lockObject)
            {
                if (_gpioController == null)
                {
                    try
                    {
                        Debug.WriteLine("初始化共享GPIO控制器...");
                        _gpioController = new GpioController();
                        Debug.WriteLine("共享GPIO控制器初始化成功");
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"GPIO控制器初始化失败: {ex.Message}");
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// 获取 GPIO 控制器实例
        /// </summary>
        public GpioController GetController()
        {
            if (_gpioController == null)
            {
                InitializeController();
            }
            return _gpioController;
        }

        /// <summary>
        /// 初始化并打开指定引脚
        /// </summary>
        /// <param name="pin">引脚编号</param>
        /// <param name="mode">引脚模式</param>
        public void InitializePin(int pin, PinMode mode)
        {
            lock (_lockObject)
            {
                try
                {
                    if (_gpioController == null)
                    {
                        InitializeController();
                    }

                    if (pin < 0 || pin >= MaxPins)
                    {
                        throw new ArgumentOutOfRangeException(nameof(pin), $"引脚编号必须在 0-{MaxPins - 1} 之间");
                    }

                    if (!_openPins[pin])
                    {
                        Debug.WriteLine($"初始化引脚 {pin}, 模式: {mode}");
                        _gpioController.OpenPin(pin, mode);
                        _openPins[pin] = true;
                        Debug.WriteLine($"引脚 {pin} 初始化成功");
                    }
                    else
                    {
                        Debug.WriteLine($"引脚 {pin} 已经打开");
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"初始化引脚 {pin} 失败: {ex.Message}");
                    throw;
                }
            }
        }

        /// <summary>
        /// 检查引脚是否已打开
        /// </summary>
        /// <param name="pin">引脚编号</param>
        public bool IsPinOpen(int pin)
        {
            if (pin < 0 || pin >= MaxPins)
                return false;
            return _openPins[pin];
        }

        /// <summary>
        /// 写入引脚电平值
        /// </summary>
        /// <param name="pin">引脚编号</param>
        /// <param name="value">电平值</param>
        public void WritePin(int pin, PinValue value)
        {
            if (_gpioController == null)
            {
                throw new InvalidOperationException("GPIO控制器未初始化");
            }

            if (!IsPinOpen(pin))
            {
                throw new InvalidOperationException($"引脚 {pin} 未打开");
            }

            _gpioController.Write(pin, value);
        }

        /// <summary>
        /// 读取引脚电平值
        /// </summary>
        /// <param name="pin">引脚编号</param>
        /// <returns>电平值</returns>
        public PinValue ReadPin(int pin)
        {
            if (_gpioController == null)
            {
                throw new InvalidOperationException("GPIO控制器未初始化");
            }

            if (!IsPinOpen(pin))
            {
                throw new InvalidOperationException($"引脚 {pin} 未打开");
            }

            return _gpioController.Read(pin);
        }

        /// <summary>
        /// 释放指定引脚
        /// </summary>
        /// <param name="pin">引脚编号</param>
        public void ReleasePin(int pin)
        {
            lock (_lockObject)
            {
                try
                {
                    if (pin >= 0 && pin < MaxPins && _gpioController != null && _openPins[pin])
                    {
                        _gpioController.Write(pin, PinValue.Low);
                        _gpioController.ClosePin(pin);
                        _openPins[pin] = false;
                        Debug.WriteLine($"引脚 {pin} 已释放");
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"释放引脚 {pin} 失败: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// 释放所有资源
        /// </summary>
        public void Dispose()
        {
            lock (_lockObject)
            {
                try
                {
                    Debug.WriteLine("开始清理共享GPIO控制器...");

                    if (_gpioController != null)
                    {
                        // 关闭所有打开的引脚
                        for (int pin = 0; pin < MaxPins; pin++)
                        {
                            if (_openPins[pin])
                            {
                                ReleasePin(pin);
                            }
                        }

                        _gpioController.Dispose();
                        _gpioController = null;
                        Debug.WriteLine("共享GPIO控制器清理完成");
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"清理GPIO控制器时发生错误: {ex.Message}");
                }
            }
        }
    }
}

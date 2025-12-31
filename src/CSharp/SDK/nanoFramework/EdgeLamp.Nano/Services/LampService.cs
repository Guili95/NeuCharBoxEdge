// NeuCharBox Edge Lamp - .NET nanoFramework 版本
// 灯控制服务 - 用于控制 LED 灯闪烁

using System;
using System.Device.Gpio;
using System.Diagnostics;
using System.Threading;

namespace EdgeLamp.Nano.Services
{
    /// <summary>
    /// 灯控制服务（适用于 .NET nanoFramework）
    /// </summary>
    public class LampService : IDisposable
    {
        private readonly GpioService _gpioService;
        
        /// <summary>
        /// GPIO 引脚编号
        /// ESP32 常用引脚：2（板载LED）, 4, 5, 12-15, 16-19, 21-23, 25-27, 32-33
        /// 可通过构造函数或配置更改
        /// </summary>
        private readonly int _gpioPin;
        
        private bool _isRunning = false;
        private Thread _blinkThread;

        // 状态跟踪字段
        private DateTime _startTime;
        private int _currentTimes = 0;
        private int _targetTimes = 0;
        private int _currentIntervalMs = 0;
        private bool _isAsync = false;

        /// <summary>
        /// 默认 GPIO 引脚（ESP32 板载 LED 通常为 GPIO 2）
        /// </summary>
        public const int DefaultGpioPin = 2;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="gpioService">GPIO 服务实例</param>
        /// <param name="gpioPin">控制灯的 GPIO 引脚编号</param>
        public LampService(GpioService gpioService, int gpioPin = DefaultGpioPin)
        {
            _gpioService = gpioService;
            _gpioPin = gpioPin;

            try
            {
                Debug.WriteLine($"LampService 初始化，使用 GPIO 引脚: {_gpioPin}");
                InitializeGpio();
                Debug.WriteLine("LampService 初始化完成");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LampService 初始化失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 初始化 GPIO
        /// </summary>
        private void InitializeGpio()
        {
            try
            {
                Debug.WriteLine("开始初始化GPIO...");

                // 初始化灯光控制引脚
                _gpioService.InitializePin(_gpioPin, PinMode.Output);

                // 测试引脚
                Debug.WriteLine("测试引脚...");
                _gpioService.WritePin(_gpioPin, PinValue.High);
                Thread.Sleep(100);
                _gpioService.WritePin(_gpioPin, PinValue.Low);
                Debug.WriteLine("引脚测试完成");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GPIO初始化失败: {ex.Message}");
                throw new Exception($"GPIO初始化失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 开始同步闪烁（阻塞调用）
        /// </summary>
        /// <param name="times">闪烁次数，-1表示无限闪烁</param>
        /// <param name="intervalMs">闪烁间隔（毫秒）</param>
        /// <param name="forceRestart">是否强制重启</param>
        public void StartBlinking(int times = -1, int intervalMs = 1000, bool forceRestart = false)
        {
            if (_isRunning)
            {
                if (forceRestart)
                {
                    Debug.WriteLine("强制停止当前闪烁任务，开始新任务");
                    StopBlinking();
                    Thread.Sleep(100);
                }
                else
                {
                    Debug.WriteLine("灯已在闪烁中，忽略新的闪烁请求");
                    return;
                }
            }

            try
            {
                Debug.WriteLine($"开始闪烁: 次数={times}, 间隔={intervalMs}ms");

                if (!_gpioService.IsPinOpen(_gpioPin))
                {
                    Debug.WriteLine($"引脚 {_gpioPin} 未打开，尝试重新打开...");
                    _gpioService.InitializePin(_gpioPin, PinMode.Output);
                }

                // 初始化状态
                _isRunning = true;
                _isAsync = false;
                _startTime = DateTime.UtcNow;
                _currentTimes = 0;
                _targetTimes = times;
                _currentIntervalMs = intervalMs;

                Debug.WriteLine("开始闪烁循环...");

                while (_isRunning && (times == -1 || _currentTimes < times))
                {
                    try
                    {
                        // 输出高电平
                        _gpioService.WritePin(_gpioPin, PinValue.High);
                        Thread.Sleep(intervalMs);

                        // 输出低电平
                        _gpioService.WritePin(_gpioPin, PinValue.Low);
                        Thread.Sleep(intervalMs);

                        if (times != -1)
                        {
                            _currentTimes++;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"闪烁循环中发生错误: {ex.Message}");
                        break;
                    }
                }

                // 确保最后是关闭状态
                if (_gpioService.IsPinOpen(_gpioPin))
                {
                    _gpioService.WritePin(_gpioPin, PinValue.Low);
                }

                Debug.WriteLine("同步灯闪烁完成");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"启动闪烁失败: {ex.Message}");
                throw;
            }
            finally
            {
                _isRunning = false;
                _currentTimes = 0;
                _targetTimes = 0;
                _currentIntervalMs = 0;
            }
        }

        /// <summary>
        /// 开始异步闪烁（非阻塞调用）
        /// </summary>
        /// <param name="times">闪烁次数，-1表示无限闪烁</param>
        /// <param name="intervalMs">闪烁间隔（毫秒）</param>
        /// <param name="forceRestart">是否强制重启</param>
        public void StartBlinkingAsync(int times = -1, int intervalMs = 1000, bool forceRestart = false)
        {
            if (_isRunning)
            {
                if (forceRestart)
                {
                    Debug.WriteLine("强制停止当前闪烁任务，开始新任务");
                    StopBlinking();
                    Thread.Sleep(100);
                }
                else
                {
                    Debug.WriteLine("灯已在闪烁中，忽略新的闪烁请求");
                    return;
                }
            }

            // 初始化状态
            _isRunning = true;
            _isAsync = true;
            _startTime = DateTime.UtcNow;
            _currentTimes = 0;
            _targetTimes = times;
            _currentIntervalMs = intervalMs;

            // 在新线程中运行灯闪烁控制
            _blinkThread = new Thread(() =>
            {
                try
                {
                    Debug.WriteLine($"开始异步闪烁: 次数={times}, 间隔={intervalMs}ms");

                    if (!_gpioService.IsPinOpen(_gpioPin))
                    {
                        Debug.WriteLine($"引脚 {_gpioPin} 未打开，尝试重新打开...");
                        _gpioService.InitializePin(_gpioPin, PinMode.Output);
                    }

                    Debug.WriteLine("开始异步闪烁循环...");

                    while (_isRunning && (times == -1 || _currentTimes < times))
                    {
                        try
                        {
                            // 输出高电平
                            _gpioService.WritePin(_gpioPin, PinValue.High);
                            Thread.Sleep(intervalMs);

                            // 输出低电平
                            _gpioService.WritePin(_gpioPin, PinValue.Low);
                            Thread.Sleep(intervalMs);

                            if (times != -1)
                            {
                                _currentTimes++;
                            }
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"异步闪烁循环中发生错误: {ex.Message}");
                            break;
                        }
                    }

                    // 确保最后是关闭状态
                    if (_gpioService.IsPinOpen(_gpioPin))
                    {
                        _gpioService.WritePin(_gpioPin, PinValue.Low);
                    }

                    Debug.WriteLine("异步灯闪烁完成");
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"异步启动闪烁失败: {ex.Message}");
                }
                finally
                {
                    _isRunning = false;
                    _currentTimes = 0;
                    _targetTimes = 0;
                    _currentIntervalMs = 0;
                }
            });

            _blinkThread.Start();
        }

        /// <summary>
        /// 停止闪烁
        /// </summary>
        public void StopBlinking()
        {
            try
            {
                Debug.WriteLine("停止闪烁...");
                _isRunning = false;

                if (_gpioService.IsPinOpen(_gpioPin))
                {
                    _gpioService.WritePin(_gpioPin, PinValue.Low);
                    Debug.WriteLine($"引脚 {_gpioPin} 设置为低电平");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"停止闪烁失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 打开灯
        /// </summary>
        public void TurnOn()
        {
            try
            {
                if (!_gpioService.IsPinOpen(_gpioPin))
                {
                    _gpioService.InitializePin(_gpioPin, PinMode.Output);
                }
                _gpioService.WritePin(_gpioPin, PinValue.High);
                Debug.WriteLine($"灯已打开 (引脚 {_gpioPin})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"打开灯失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 关闭灯
        /// </summary>
        public void TurnOff()
        {
            try
            {
                if (_gpioService.IsPinOpen(_gpioPin))
                {
                    _gpioService.WritePin(_gpioPin, PinValue.Low);
                }
                Debug.WriteLine($"灯已关闭 (引脚 {_gpioPin})");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"关闭灯失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning => _isRunning;

        /// <summary>
        /// 获取灯状态
        /// </summary>
        public LampStatus GetStatus()
        {
            return new LampStatus
            {
                IsRunning = _isRunning,
                IsAsync = _isAsync,
                StartTime = _startTime,
                CurrentTimes = _currentTimes,
                TargetTimes = _targetTimes,
                CurrentIntervalMs = _currentIntervalMs,
                GpioPin = _gpioPin
            };
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            try
            {
                Debug.WriteLine("开始清理LampService资源...");
                StopBlinking();
                // 注意：不需要释放GPIO服务，因为它是共享的
                Debug.WriteLine("LampService资源清理完成");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"清理LampService时发生错误: {ex.Message}");
            }
        }
    }

    /// <summary>
    /// 灯状态信息
    /// </summary>
    public class LampStatus
    {
        /// <summary>
        /// 是否正在运行
        /// </summary>
        public bool IsRunning { get; set; }

        /// <summary>
        /// 是否为异步模式
        /// </summary>
        public bool IsAsync { get; set; }

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTime { get; set; }

        /// <summary>
        /// 当前已完成次数
        /// </summary>
        public int CurrentTimes { get; set; }

        /// <summary>
        /// 目标次数（-1表示无限循环）
        /// </summary>
        public int TargetTimes { get; set; }

        /// <summary>
        /// 当前闪烁间隔（毫秒）
        /// </summary>
        public int CurrentIntervalMs { get; set; }

        /// <summary>
        /// GPIO 引脚编号
        /// </summary>
        public int GpioPin { get; set; }
    }
}

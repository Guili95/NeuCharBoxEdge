// NeuCharBox Edge LED - .NET nanoFramework 版本
// 主程序入口

using System;
using System.Diagnostics;
using System.Threading;
using System.Net.NetworkInformation;
using EdgeLed.Nano.Services;
using EdgeLed.Nano.WebServer;

namespace EdgeLed.Nano
{
    /// <summary>
    /// 主程序
    /// </summary>
    public class Program
    {
        // 配置常量
        private const int WebServerPort = 80;
        
        // TM1637 引脚配置（ESP32）
        private const int ClockPin = 4;   // CLK 引脚
        private const int DataPin = 5;    // DIO 引脚

        /// <summary>
        /// 程序入口点
        /// </summary>
        public static void Main()
        {
            Debug.WriteLine("========================================");
            Debug.WriteLine("NeuCharBox Edge LED - nanoFramework");
            Debug.WriteLine("TM1637 四位数码管控制器");
            Debug.WriteLine("========================================");

            TM1637DisplayService displayService = null;
            LedWebServer webServer = null;

            try
            {
                // 1. 等待网络连接
                Debug.WriteLine("等待网络连接...");
                WaitForNetwork();

                // 2. 初始化 TM1637 显示服务
                Debug.WriteLine($"初始化 TM1637 显示服务 (CLK: GPIO{ClockPin}, DIO: GPIO{DataPin})...");
                displayService = new TM1637DisplayService(ClockPin, DataPin);

                // 3. 设置亮度
                displayService.SetBrightness(7);

                // 4. 启动 Web 服务器
                Debug.WriteLine($"启动 Web 服务器 (端口: {WebServerPort})...");
                webServer = new LedWebServer(displayService, WebServerPort);
                webServer.Start();

                // 显示设备 IP 地址
                PrintNetworkInfo();

                // 5. 显示启动动画
                Debug.WriteLine("显示启动动画...");
                ShowStartupAnimation(displayService);

                Debug.WriteLine("服务已就绪，等待 HTTP 请求...");
                Debug.WriteLine("API 端点:");
                Debug.WriteLine("  GET /api/led/status - 获取状态");
                Debug.WriteLine("  GET /api/led/number?value=1234 - 显示数字");
                Debug.WriteLine("  GET /api/led/text?value=ABCD - 显示文本");
                Debug.WriteLine("  GET /api/led/time?hours=12&minutes=30 - 显示时间");
                Debug.WriteLine("  GET /api/led/temperature?value=25.5 - 显示温度");
                Debug.WriteLine("  GET /api/led/brightness?value=7 - 设置亮度");
                Debug.WriteLine("  GET /api/led/clear - 清空显示");

                // 主循环 - 保持程序运行，可选择性显示时间
                bool showClock = true;
                int lastSecond = -1;

                while (true)
                {
                    Thread.Sleep(1000);

                    if (showClock)
                    {
                        // 每秒更新一次时间显示
                        DateTime now = DateTime.UtcNow;
                        if (now.Second != lastSecond)
                        {
                            lastSecond = now.Second;
                            // 冒号每秒闪烁
                            displayService.ShowTime(now.Hour, now.Minute, now.Second % 2 == 0);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"程序异常: {ex.Message}");
                Debug.WriteLine($"堆栈: {ex.StackTrace}");

                // 显示错误代码
                if (displayService != null)
                {
                    try
                    {
                        displayService.Show("Err ");
                    }
                    catch { }
                }
            }
            finally
            {
                // 清理资源
                webServer?.Dispose();
                displayService?.Dispose();
            }
        }

        /// <summary>
        /// 显示启动动画
        /// </summary>
        private static void ShowStartupAnimation(TM1637DisplayService display)
        {
            // 滚动显示 "HELO"
            display.Show("    ");
            Thread.Sleep(200);
            display.Show("   H");
            Thread.Sleep(200);
            display.Show("  HE");
            Thread.Sleep(200);
            display.Show(" HEL");
            Thread.Sleep(200);
            display.Show("HELO");
            Thread.Sleep(500);

            // 倒数
            for (int i = 3; i >= 0; i--)
            {
                display.DisplayNumber(i);
                Thread.Sleep(300);
            }

            // 清空
            display.Clear();
            Thread.Sleep(200);
        }

        /// <summary>
        /// 等待网络连接就绪
        /// </summary>
        private static void WaitForNetwork()
        {
            int retryCount = 0;
            const int maxRetries = 60;

            while (retryCount < maxRetries)
            {
                NetworkInterface[] networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
                
                foreach (NetworkInterface ni in networkInterfaces)
                {
                    if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                        ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet)
                    {
                        if (ni.IPv4Address != null && 
                            ni.IPv4Address != "0.0.0.0" &&
                            ni.IPv4Address.Length > 0)
                        {
                            Debug.WriteLine($"网络已连接: {ni.IPv4Address}");
                            return;
                        }
                    }
                }

                retryCount++;
                Debug.WriteLine($"等待网络... ({retryCount}/{maxRetries})");
                Thread.Sleep(1000);
            }

            Debug.WriteLine("警告: 网络连接超时，继续启动...");
        }

        /// <summary>
        /// 打印网络信息
        /// </summary>
        private static void PrintNetworkInfo()
        {
            Debug.WriteLine("----------------------------------------");
            Debug.WriteLine("网络信息:");

            NetworkInterface[] networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
            
            foreach (NetworkInterface ni in networkInterfaces)
            {
                Debug.WriteLine($"  接口: {ni.NetworkInterfaceType}");
                Debug.WriteLine($"  IP 地址: {ni.IPv4Address}");
                Debug.WriteLine($"  子网掩码: {ni.IPv4SubnetMask}");
                Debug.WriteLine($"  网关: {ni.IPv4GatewayAddress}");
            }

            Debug.WriteLine("----------------------------------------");
        }
    }
}

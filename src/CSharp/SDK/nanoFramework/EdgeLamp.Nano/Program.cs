// NeuCharBox Edge Lamp - .NET nanoFramework 版本
// 主程序入口

using System;
using System.Diagnostics;
using System.Threading;
using System.Net.NetworkInformation;
using EdgeLamp.Nano.Services;
using EdgeLamp.Nano.WebServer;

namespace EdgeLamp.Nano
{
    /// <summary>
    /// 主程序
    /// </summary>
    public class Program
    {
        // 配置常量
        private const int WebServerPort = 80;
        private const int LampGpioPin = 2;  // ESP32 板载 LED

        // WiFi 配置（根据实际情况修改）
        private const string WiFiSSID = "YourWiFiSSID";
        private const string WiFiPassword = "YourWiFiPassword";

        /// <summary>
        /// 程序入口点
        /// </summary>
        public static void Main()
        {
            Debug.WriteLine("========================================");
            Debug.WriteLine("NeuCharBox Edge Lamp - nanoFramework");
            Debug.WriteLine("========================================");

            GpioService gpioService = null;
            LampService lampService = null;
            LampWebServer webServer = null;

            try
            {
                // 1. 等待网络连接
                Debug.WriteLine("等待网络连接...");
                WaitForNetwork();

                // 2. 初始化 GPIO 服务
                Debug.WriteLine("初始化 GPIO 服务...");
                gpioService = new GpioService();

                // 3. 初始化灯服务
                Debug.WriteLine($"初始化灯服务 (GPIO 引脚: {LampGpioPin})...");
                lampService = new LampService(gpioService, LampGpioPin);

                // 4. 启动 Web 服务器
                Debug.WriteLine($"启动 Web 服务器 (端口: {WebServerPort})...");
                webServer = new LampWebServer(lampService, WebServerPort);
                webServer.Start();

                // 显示设备 IP 地址
                PrintNetworkInfo();

                // 5. 灯闪烁 3 次表示启动成功
                Debug.WriteLine("启动成功，灯闪烁 3 次...");
                lampService.StartBlinking(3, 200);

                Debug.WriteLine("服务已就绪，等待 HTTP 请求...");
                Debug.WriteLine("API 端点:");
                Debug.WriteLine("  GET /api/lamp/status - 获取状态");
                Debug.WriteLine("  GET /api/lamp/on - 打开灯");
                Debug.WriteLine("  GET /api/lamp/off - 关闭灯");
                Debug.WriteLine("  GET /api/lamp/blink?times=5&interval=500 - 闪烁");
                Debug.WriteLine("  GET /api/lamp/stop - 停止闪烁");

                // 主循环 - 保持程序运行
                while (true)
                {
                    Thread.Sleep(10000);
                    
                    // 可在此添加心跳、OTA 检查等逻辑
                    Debug.WriteLine($"[{DateTime.UtcNow}] 系统运行中...");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"程序异常: {ex.Message}");
                Debug.WriteLine($"堆栈: {ex.StackTrace}");

                // 快速闪烁表示错误
                if (lampService != null)
                {
                    try
                    {
                        lampService.StartBlinking(10, 100);
                    }
                    catch { }
                }
            }
            finally
            {
                // 清理资源
                webServer?.Dispose();
                lampService?.Dispose();
                gpioService?.Dispose();
            }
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
                Debug.WriteLine($"  MAC: {GetMacAddress(ni.PhysicalAddress)}");
            }

            Debug.WriteLine("----------------------------------------");
        }

        /// <summary>
        /// 获取 MAC 地址字符串
        /// </summary>
        private static string GetMacAddress(byte[] physicalAddress)
        {
            if (physicalAddress == null || physicalAddress.Length == 0)
                return "N/A";

            string mac = "";
            for (int i = 0; i < physicalAddress.Length; i++)
            {
                mac += physicalAddress[i].ToString("X2");
                if (i < physicalAddress.Length - 1)
                    mac += ":";
            }
            return mac;
        }
    }
}

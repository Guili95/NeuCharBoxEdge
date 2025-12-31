# NeuCharBox Edge SDK - .NET nanoFramework 版本

![NeuCharBox](https://github.com/user-attachments/assets/d30aca23-68ec-446d-91ee-b9327a972fb3)

本项目是 NeuCharBox Edge SDK 的 .NET nanoFramework 移植版本，专为 ESP32 等嵌入式设备设计。

## 📦 项目结构

```
nanoFramework/
├── NeuCharBoxEdge.Nano.sln        # 解决方案文件
├── README.md                       # 本文档
│
├── EdgeOTA.Nano/                   # OTA 固件更新库
│   ├── Entity/                     # 数据实体
│   │   ├── OTAConfig.cs           # OTA 配置
│   │   └── OTAEdgeConfig.cs       # 边缘设备配置
│   ├── Request/                    # 请求类
│   │   └── OTARequest.cs          # OTA 请求定义
│   ├── Response/                   # 响应类
│   │   ├── OTABaseResponse.cs     # 基础响应
│   │   ├── OTAResponse.cs         # OTA 响应
│   │   └── CheckForUpdateResponse.cs
│   └── OTAHelper.cs               # OTA 帮助类
│
├── EdgeLamp.Nano/                  # LED 灯控制示例
│   ├── Services/
│   │   ├── GpioService.cs         # GPIO 服务
│   │   └── LampService.cs         # 灯控制服务
│   ├── WebServer/
│   │   └── LampWebServer.cs       # HTTP API 服务器
│   └── Program.cs                  # 主程序
│
└── EdgeLed.Nano/                   # TM1637 数码管控制示例
    ├── Services/
    │   └── TM1637DisplayService.cs # TM1637 驱动
    ├── WebServer/
    │   └── LedWebServer.cs         # HTTP API 服务器
    └── Program.cs                   # 主程序
```

## 🎯 支持的设备

- ESP32 全系列 (ESP32, ESP32-S2, ESP32-S3, ESP32-C3, ESP32-C6)
- STM32 系列
- 其他 .NET nanoFramework 支持的设备

## 🚀 快速开始

### 前提条件

1. 安装 [Visual Studio 2022](https://visualstudio.microsoft.com/)
2. 安装 [.NET nanoFramework 扩展](https://marketplace.visualstudio.com/items?itemName=nanoframework.nanoFramework-VS2022-Extension)
3. 一块支持的开发板（如 ESP32-DevKitC）

### 烧录固件

1. 使用 [nanoff](https://github.com/nanoframework/nanoFirmwareFlasher) 工具为设备烧录 nanoFramework 固件：

```bash
# 安装 nanoff
dotnet tool install -g nanoff

# 烧录 ESP32 固件
nanoff --target ESP32_REV0 --serialport COM3 --update
```

### 构建和部署

1. 在 Visual Studio 中打开 `NeuCharBoxEdge.Nano.sln`
2. 还原 NuGet 包
3. 选择目标项目（EdgeLamp.Nano 或 EdgeLed.Nano）
4. 连接设备并选择正确的 COM 端口
5. 按 F5 部署并运行

## 📚 项目说明

### EdgeOTA.Nano - OTA 固件更新库

提供固件在线更新功能：

```csharp
using EdgeOTA.Nano;
using EdgeOTA.Nano.Request;

// 检查更新
var request = new GetRemoteVersionInfoRequest
{
    UID = "user-id",
    DID = "device-id",
    FirmwareType = OTAHelper.FirmwareType_Edge,
    AppKey = "your-app-key",
    AppSecret = "your-app-secret"
};

var result = OTAHelper.GetRemoteVersionInfo(
    "https://your-server.com",
    "/api/ota/version",
    request,
    "bearer-token"
);

if (result.Success)
{
    Debug.WriteLine($"远程版本: {result.Data}");
}
```

### EdgeLamp.Nano - LED 灯控制

控制 GPIO 引脚来实现 LED 灯的开关和闪烁：

```csharp
using EdgeLamp.Nano.Services;

// 初始化
var gpioService = new GpioService();
var lampService = new LampService(gpioService, gpioPin: 2);

// 打开灯
lampService.TurnOn();

// 关闭灯
lampService.TurnOff();

// 闪烁 5 次，间隔 500ms
lampService.StartBlinkingAsync(times: 5, intervalMs: 500);

// 停止闪烁
lampService.StopBlinking();
```

**HTTP API 端点：**

| 端点 | 方法 | 说明 |
|------|------|------|
| `/api/lamp/status` | GET | 获取灯状态 |
| `/api/lamp/on` | GET | 打开灯 |
| `/api/lamp/off` | GET | 关闭灯 |
| `/api/lamp/blink?times=5&interval=500` | GET | 开始闪烁 |
| `/api/lamp/stop` | GET | 停止闪烁 |

### EdgeLed.Nano - TM1637 数码管控制

控制 TM1637 四位数码管显示：

```csharp
using EdgeLed.Nano.Services;

// 初始化 (CLK=GPIO4, DIO=GPIO5)
var display = new TM1637DisplayService(clockPin: 4, dataPin: 5);

// 显示数字
display.DisplayNumber(1234);

// 显示文本 (支持 0-9, A-F)
display.Show("ABCD");

// 显示时间
display.ShowTime(12, 30);

// 显示温度
display.DisplayTemperature(25.5);

// 设置亮度 (0-7)
display.SetBrightness(5);

// 清空显示
display.Clear();
```

**HTTP API 端点：**

| 端点 | 方法 | 说明 |
|------|------|------|
| `/api/led/status` | GET | 获取显示状态 |
| `/api/led/number?value=1234` | GET | 显示数字 |
| `/api/led/text?value=ABCD` | GET | 显示文本 |
| `/api/led/time?hours=12&minutes=30` | GET | 显示时间 |
| `/api/led/temperature?value=25.5` | GET | 显示温度 |
| `/api/led/brightness?value=7` | GET | 设置亮度 |
| `/api/led/clear` | GET | 清空显示 |

## 🔌 硬件连接

### EdgeLamp - LED 灯

| ESP32 引脚 | 连接 |
|-----------|------|
| GPIO 2    | LED 正极（通过限流电阻） |
| GND       | LED 负极 |

> 注：ESP32 的 GPIO 2 通常连接板载 LED

### EdgeLed - TM1637

| ESP32 引脚 | TM1637 引脚 |
|-----------|------------|
| GPIO 4    | CLK        |
| GPIO 5    | DIO        |
| 3.3V      | VCC        |
| GND       | GND        |

## 🔧 配置

### WiFi 配置

在部署前，需要在设备上配置 WiFi 连接。可以使用以下方式之一：

1. **使用 nanoFramework 配置工具**
2. **在代码中配置**（仅用于开发）：

```csharp
// 在 Program.cs 中添加
WirelessAP.Configure("YourSSID", "YourPassword");
```

### GPIO 引脚配置

可以在各项目的 `Program.cs` 中修改默认引脚配置：

```csharp
// EdgeLamp.Nano/Program.cs
private const int LampGpioPin = 2;  // 修改为实际使用的引脚

// EdgeLed.Nano/Program.cs
private const int ClockPin = 4;  // TM1637 CLK 引脚
private const int DataPin = 5;   // TM1637 DIO 引脚
```

## 📋 与原版的区别

| 特性 | 原版 (.NET 8) | nanoFramework 版本 |
|------|--------------|-------------------|
| 异步支持 | async/await | Thread |
| JSON 处理 | System.Text.Json | nanoFramework.Json |
| HTTP 服务 | ASP.NET Core | HttpListener |
| HTTP 客户端 | HttpClient | HttpWebRequest |
| 文件系统 | System.IO | nanoFramework 内部存储 |
| 依赖注入 | 完整 DI 容器 | 手动管理 |
| 日志 | ILogger | Debug.WriteLine |

## 🔒 安全注意事项

1. **WiFi 凭据**：不要在代码中硬编码 WiFi 密码，使用配置工具
2. **API 安全**：生产环境中应添加认证机制
3. **OTA 更新**：验证固件签名以防止恶意更新

## 📝 许可证

本项目采用 MIT 许可证。详见 [LICENSE](../../../LICENSE) 文件。

## 🤝 贡献

欢迎提交 Issue 和 Pull Request！

## 📞 联系方式

- 官网：[https://www.senparc.com](https://www.senparc.com)
- GitHub：[https://github.com/Senparc](https://github.com/Senparc)

---

**NeuCharBox** - 物理世界操作系统 | AI 中枢设备

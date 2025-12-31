# NeuCharBox Edge SDK - .NET nanoFramework 版本

![NeuCharBox](https://github.com/user-attachments/assets/d30aca23-68ec-446d-91ee-b9327a972fb3)

本项目是 NeuCharBox Edge SDK 的 .NET nanoFramework 移植版本，专为 ESP32 等嵌入式设备设计。

## 📦 项目结构

```
nanoFramework/
├── NeuCharBoxEdge.Nano.sln        # 解决方案文件
├── README.md                       # 英文文档
├── README.zh-CN.md                # 本文档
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

- **ESP32 全系列**
  - ESP32 (REV0, REV3)
  - ESP32-S2
  - ESP32-S3
  - ESP32-C3
  - ESP32-C6
- **STM32 系列**
- **其他 .NET nanoFramework 支持的设备**

## 🚀 快速开始

### 1. 环境准备

#### 安装开发工具

1. 下载并安装 [Visual Studio 2022](https://visualstudio.microsoft.com/)（社区版免费）
2. 在 Visual Studio 中安装 .NET nanoFramework 扩展：
   - 工具 → 扩展和更新 → 联机
   - 搜索 "nanoFramework"
   - 安装 ".NET nanoFramework VS Extension"

#### 安装固件烧录工具

```bash
# 安装 .NET nanoFramework 固件烧录工具
dotnet tool install -g nanoff
```

### 2. 准备硬件

准备一块 ESP32 开发板（如 ESP32-DevKitC），通过 USB 连接到电脑。

### 3. 烧录 nanoFramework 固件

```bash
# 查看可用的固件列表
nanoff --listboards

# 为 ESP32 烧录固件（根据你的板子型号选择）
nanoff --target ESP32_REV0 --serialport COM3 --update

# ESP32-S3 示例
nanoff --target ESP32_S3 --serialport COM3 --update

# ESP32-C3 示例
nanoff --target ESP32_C3 --serialport COM3 --update
```

> 💡 **提示**：Windows 上 COM 端口通常是 COM3、COM4 等；Linux 上是 `/dev/ttyUSB0`；Mac 上是 `/dev/cu.usbserial-*`

### 4. 构建和部署

1. 用 Visual Studio 打开 `NeuCharBoxEdge.Nano.sln`
2. 右键点击解决方案 → 还原 NuGet 包
3. 在 Visual Studio 的设备资源管理器中选择你的设备
4. 选择要运行的项目（EdgeLamp.Nano 或 EdgeLed.Nano）
5. 按 F5 部署并运行

## 📚 详细说明

### EdgeOTA.Nano - OTA 固件更新库

提供固件在线更新功能，支持：
- 检查远程服务器版本
- 下载固件更新包
- 版本管理

**使用示例：**

```csharp
using EdgeOTA.Nano;
using EdgeOTA.Nano.Request;

// 创建版本检查请求
var request = new GetRemoteVersionInfoRequest
{
    UID = "用户ID",
    DID = "设备ID",
    FirmwareType = OTAHelper.FirmwareType_Edge,
    AppKey = "应用Key",
    AppSecret = "应用密钥"
};

// 检查远程版本
var result = OTAHelper.GetRemoteVersionInfo(
    "https://your-server.com",    // 服务器地址
    "/api/ota/version",           // API 路径
    request,
    "bearer-token"                // 认证令牌
);

if (result.Success)
{
    Debug.WriteLine($"远程版本: {result.Data}");
    
    // 检查是否需要更新
    var checkResult = OTAHelper.CheckForUpdate(new CheckForUpdateRequest
    {
        UID = "用户ID",
        DID = "设备ID",
        FirmwareType = OTAHelper.FirmwareType_Edge
    });
    
    if (checkResult.Success && checkResult.Data.IsNeedUpdate)
    {
        Debug.WriteLine("发现新版本，准备更新...");
    }
}
```

### EdgeLamp.Nano - LED 灯控制

控制 GPIO 引脚来实现 LED 灯的开关和闪烁。

**代码示例：**

```csharp
using EdgeLamp.Nano.Services;

// 初始化 GPIO 服务（共享）
var gpioService = new GpioService();

// 初始化灯服务，指定 GPIO 引脚
var lampService = new LampService(gpioService, gpioPin: 2);

// 基本操作
lampService.TurnOn();   // 打开灯
lampService.TurnOff();  // 关闭灯

// 同步闪烁（会阻塞当前线程）
lampService.StartBlinking(times: 5, intervalMs: 500);

// 异步闪烁（不阻塞）
lampService.StartBlinkingAsync(times: 10, intervalMs: 300);

// 无限闪烁
lampService.StartBlinkingAsync(times: -1, intervalMs: 1000);

// 停止闪烁
lampService.StopBlinking();

// 获取状态
LampStatus status = lampService.GetStatus();
Debug.WriteLine($"运行中: {status.IsRunning}");
Debug.WriteLine($"已完成: {status.CurrentTimes}/{status.TargetTimes}");
```

**HTTP API：**

访问 `http://<设备IP>/` 可以看到控制界面。

| 端点 | 方法 | 参数 | 说明 |
|------|------|------|------|
| `/api/lamp/status` | GET | - | 获取灯状态 |
| `/api/lamp/on` | GET | - | 打开灯 |
| `/api/lamp/off` | GET | - | 关闭灯 |
| `/api/lamp/blink` | GET | `times`: 次数<br>`interval`: 间隔(ms) | 开始闪烁 |
| `/api/lamp/stop` | GET | - | 停止闪烁 |

### EdgeLed.Nano - TM1637 数码管控制

控制 TM1637 四位七段数码管。

**代码示例：**

```csharp
using EdgeLed.Nano.Services;

// 初始化 (指定 CLK 和 DIO 引脚)
var display = new TM1637DisplayService(clockPin: 4, dataPin: 5);

// 设置亮度 (0-7)
display.SetBrightness(7);

// 显示数字 (-999 到 9999)
display.DisplayNumber(1234);
display.DisplayNumber(-42);

// 显示文本 (支持 0-9, A-F)
display.Show("ABCD");
display.Show("1234");

// 显示时间 (带冒号闪烁)
display.ShowTime(12, 30, showColon: true);

// 显示温度
display.DisplayTemperature(25.5);  // 显示 25.5
display.DisplayTemperature(-5.2); // 显示 -5.2

// 显示十六进制
display.ShowHex(0xABCD);

// 滚动显示文本
display.ScrollText("HELLO WORLD", delayMs: 300);

// 倒计时
display.Countdown(10);  // 从 10 倒数到 0

// 清空显示
display.Clear();

// 获取当前显示内容
string current = display.GetCurrentDisplay();
```

**HTTP API：**

访问 `http://<设备IP>/` 可以看到控制界面。

| 端点 | 方法 | 参数 | 说明 |
|------|------|------|------|
| `/api/led/status` | GET | - | 获取显示状态 |
| `/api/led/number` | GET | `value`: 数字 | 显示数字 |
| `/api/led/text` | GET | `value`: 文本 | 显示文本 |
| `/api/led/time` | GET | `hours`: 时<br>`minutes`: 分 | 显示时间 |
| `/api/led/temperature` | GET | `value`: 温度值 | 显示温度 |
| `/api/led/hex` | GET | `value`: 十六进制值 | 显示十六进制 |
| `/api/led/brightness` | GET | `value`: 0-7 | 设置亮度 |
| `/api/led/clear` | GET | - | 清空显示 |

## 🔌 硬件接线

### EdgeLamp - LED 灯

使用 ESP32 的 GPIO 引脚控制 LED：

```
ESP32                LED
┌─────────┐        ┌───┐
│  GPIO 2 ├───[R]──┤ + │  R = 220Ω-330Ω 限流电阻
│   GND   ├────────┤ - │
└─────────┘        └───┘
```

> 📝 ESP32 的 GPIO 2 通常连接板载 LED，可以直接使用

### EdgeLed - TM1637 数码管

```
ESP32                TM1637
┌─────────┐        ┌─────────┐
│  GPIO 4 ├────────┤  CLK    │
│  GPIO 5 ├────────┤  DIO    │
│   3.3V  ├────────┤  VCC    │
│   GND   ├────────┤  GND    │
└─────────┘        └─────────┘
```

## 🔧 配置说明

### WiFi 配置

在部署应用前，需要配置设备的 WiFi 连接：

**方法 1：使用 Device Explorer**
1. 在 Visual Studio 中打开 Device Explorer
2. 连接到设备
3. 右键 → Configure Network

**方法 2：代码配置**（仅用于开发）

```csharp
using nanoFramework.Networking;

// 连接到 WiFi
bool success = Wireless80211.ConnectTo(
    ssid: "你的WiFi名称",
    password: "你的WiFi密码"
);

if (success)
{
    Debug.WriteLine("WiFi 连接成功!");
}
```

### GPIO 引脚修改

在 `Program.cs` 中修改默认引脚：

```csharp
// EdgeLamp.Nano/Program.cs
private const int LampGpioPin = 2;  // LED 控制引脚

// EdgeLed.Nano/Program.cs
private const int ClockPin = 4;  // TM1637 CLK
private const int DataPin = 5;   // TM1637 DIO
```

### Web 服务器端口

```csharp
private const int WebServerPort = 80;  // HTTP 端口
```

## 📋 与原版对比

| 特性 | 原版 (.NET 8) | nanoFramework |
|------|--------------|---------------|
| **运行环境** | Linux/Windows | 嵌入式设备 |
| **异步编程** | async/await | Thread |
| **JSON** | System.Text.Json | nanoFramework.Json |
| **HTTP 服务** | ASP.NET Core | HttpListener |
| **HTTP 客户端** | HttpClient | HttpWebRequest |
| **依赖注入** | 内置 DI | 手动管理 |
| **日志** | ILogger | Debug.WriteLine |
| **文件系统** | 标准 IO | 内部存储 |
| **内存占用** | ~100MB | ~200KB |

## 🐛 故障排除

### 常见问题

**1. 设备无法识别**
- 检查 USB 线缆是否支持数据传输
- 安装 CP210x 或 CH340 驱动
- 尝试不同的 USB 端口

**2. 固件烧录失败**
- 按住 BOOT 按钮再上电
- 降低烧录速度：`nanoff --target ESP32_REV0 --serialport COM3 --baud 115200 --update`

**3. WiFi 连接失败**
- 确保 WiFi 名称和密码正确
- ESP32 只支持 2.4GHz WiFi
- 检查路由器是否限制了连接数

**4. GPIO 不工作**
- 确认使用了正确的 GPIO 编号
- 某些引脚有特殊用途，查阅 ESP32 引脚图
- 检查硬件连接是否正确

### 调试技巧

1. 使用 Visual Studio 的输出窗口查看 Debug.WriteLine 日志
2. 使用串口监视器查看设备输出
3. 在代码中添加更多调试信息

## 🔒 安全建议

1. **生产环境**：添加 API 认证机制
2. **WiFi 凭据**：使用安全存储，不要硬编码
3. **OTA 更新**：验证固件签名
4. **网络隔离**：将 IoT 设备放在独立网段

## 📝 许可证

MIT 许可证 - 详见 [LICENSE](../../../LICENSE)

## 🤝 参与贡献

欢迎提交 Issue 和 Pull Request！

1. Fork 本仓库
2. 创建特性分支：`git checkout -b feature/amazing-feature`
3. 提交更改：`git commit -m 'Add amazing feature'`
4. 推送分支：`git push origin feature/amazing-feature`
5. 提交 Pull Request

## 📞 联系我们

- 官网：[https://www.senparc.com](https://www.senparc.com)
- GitHub：[https://github.com/Senparc](https://github.com/Senparc)

---

**NeuCharBox** - 物理世界操作系统 | 让万物互联更简单

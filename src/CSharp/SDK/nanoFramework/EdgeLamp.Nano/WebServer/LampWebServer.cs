// NeuCharBox Edge Lamp - .NET nanoFramework 版本
// 灯控制 WebServer - 提供 HTTP API 控制灯

using System;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Threading;
using nanoFramework.Json;
using EdgeLamp.Nano.Services;

namespace EdgeLamp.Nano.WebServer
{
    /// <summary>
    /// 灯控制 Web 服务器
    /// 提供 HTTP API 用于远程控制灯
    /// </summary>
    public class LampWebServer : IDisposable
    {
        private readonly LampService _lampService;
        private readonly int _port;
        private HttpListener _listener;
        private Thread _listenerThread;
        private bool _isRunning = false;

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="lampService">灯服务实例</param>
        /// <param name="port">HTTP 服务端口</param>
        public LampWebServer(LampService lampService, int port = 80)
        {
            _lampService = lampService;
            _port = port;
        }

        /// <summary>
        /// 启动 Web 服务器
        /// </summary>
        public void Start()
        {
            if (_isRunning)
            {
                Debug.WriteLine("Web服务器已在运行中");
                return;
            }

            try
            {
                _listener = new HttpListener("http", _port);
                _listener.Start();
                _isRunning = true;

                Debug.WriteLine($"Web服务器启动成功，监听端口: {_port}");

                _listenerThread = new Thread(ListenerLoop);
                _listenerThread.Start();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Web服务器启动失败: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// 停止 Web 服务器
        /// </summary>
        public void Stop()
        {
            _isRunning = false;
            
            if (_listener != null)
            {
                _listener.Stop();
                _listener.Close();
                _listener = null;
            }

            Debug.WriteLine("Web服务器已停止");
        }

        /// <summary>
        /// 监听循环
        /// </summary>
        private void ListenerLoop()
        {
            while (_isRunning)
            {
                try
                {
                    HttpListenerContext context = _listener.GetContext();
                    ProcessRequest(context);
                }
                catch (Exception ex)
                {
                    if (_isRunning)
                    {
                        Debug.WriteLine($"处理请求时出错: {ex.Message}");
                    }
                }
            }
        }

        /// <summary>
        /// 处理 HTTP 请求
        /// </summary>
        private void ProcessRequest(HttpListenerContext context)
        {
            HttpListenerRequest request = context.Request;
            HttpListenerResponse response = context.Response;

            string path = request.RawUrl.Split('?')[0];
            Debug.WriteLine($"收到请求: {request.HttpMethod} {path}");

            try
            {
                string responseContent;
                string contentType = "application/json";

                switch (path.ToLower())
                {
                    case "/":
                    case "/index":
                        responseContent = GetIndexHtml();
                        contentType = "text/html";
                        break;

                    case "/api/lamp/status":
                        responseContent = HandleGetStatus();
                        break;

                    case "/api/lamp/on":
                        responseContent = HandleTurnOn();
                        break;

                    case "/api/lamp/off":
                        responseContent = HandleTurnOff();
                        break;

                    case "/api/lamp/blink":
                        responseContent = HandleBlink(request);
                        break;

                    case "/api/lamp/stop":
                        responseContent = HandleStop();
                        break;

                    default:
                        response.StatusCode = 404;
                        responseContent = CreateJsonResponse(false, "接口不存在", null);
                        break;
                }

                byte[] buffer = Encoding.UTF8.GetBytes(responseContent);
                response.ContentLength64 = buffer.Length;
                response.ContentType = contentType;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"处理请求异常: {ex.Message}");
                response.StatusCode = 500;
                string errorResponse = CreateJsonResponse(false, ex.Message, null);
                byte[] buffer = Encoding.UTF8.GetBytes(errorResponse);
                response.ContentLength64 = buffer.Length;
                response.ContentType = "application/json";
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            finally
            {
                response.Close();
            }
        }

        /// <summary>
        /// 获取首页 HTML
        /// </summary>
        private string GetIndexHtml()
        {
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <meta name='viewport' content='width=device-width, initial-scale=1'>
    <title>NeuCharBox Edge Lamp</title>
    <style>
        body { font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; }
        h1 { color: #333; text-align: center; }
        .btn { display: block; width: 100%; padding: 15px; margin: 10px 0; font-size: 18px; 
               border: none; border-radius: 5px; cursor: pointer; }
        .btn-on { background: #4CAF50; color: white; }
        .btn-off { background: #f44336; color: white; }
        .btn-blink { background: #2196F3; color: white; }
        .status { padding: 15px; background: #f5f5f5; border-radius: 5px; margin: 15px 0; }
        .input-group { margin: 10px 0; }
        .input-group label { display: block; margin-bottom: 5px; }
        .input-group input { width: 100%; padding: 10px; box-sizing: border-box; }
    </style>
</head>
<body>
    <h1>🔆 NeuCharBox Edge Lamp</h1>
    <div class='status' id='status'>状态: 未知</div>
    <button class='btn btn-on' onclick='turnOn()'>打开灯</button>
    <button class='btn btn-off' onclick='turnOff()'>关闭灯</button>
    <div class='input-group'>
        <label>闪烁次数 (-1 为无限):</label>
        <input type='number' id='times' value='5'>
    </div>
    <div class='input-group'>
        <label>间隔时间 (毫秒):</label>
        <input type='number' id='interval' value='500'>
    </div>
    <button class='btn btn-blink' onclick='blink()'>开始闪烁</button>
    <button class='btn btn-off' onclick='stop()'>停止闪烁</button>
    <script>
        function updateStatus() {
            fetch('/api/lamp/status')
                .then(r => r.json())
                .then(d => {
                    let s = d.data;
                    document.getElementById('status').innerHTML = 
                        '状态: ' + (s.IsRunning ? '运行中' : '停止') + 
                        '<br>已完成: ' + s.CurrentTimes + '/' + s.TargetTimes +
                        '<br>GPIO引脚: ' + s.GpioPin;
                });
        }
        function turnOn() { fetch('/api/lamp/on').then(() => updateStatus()); }
        function turnOff() { fetch('/api/lamp/off').then(() => updateStatus()); }
        function stop() { fetch('/api/lamp/stop').then(() => updateStatus()); }
        function blink() {
            let times = document.getElementById('times').value;
            let interval = document.getElementById('interval').value;
            fetch('/api/lamp/blink?times=' + times + '&interval=' + interval)
                .then(() => updateStatus());
        }
        updateStatus();
        setInterval(updateStatus, 2000);
    </script>
</body>
</html>";
        }

        /// <summary>
        /// 处理获取状态请求
        /// </summary>
        private string HandleGetStatus()
        {
            var status = _lampService.GetStatus();
            return CreateJsonResponse(true, "成功", status);
        }

        /// <summary>
        /// 处理打开灯请求
        /// </summary>
        private string HandleTurnOn()
        {
            _lampService.TurnOn();
            return CreateJsonResponse(true, "灯已打开", null);
        }

        /// <summary>
        /// 处理关闭灯请求
        /// </summary>
        private string HandleTurnOff()
        {
            _lampService.TurnOff();
            return CreateJsonResponse(true, "灯已关闭", null);
        }

        /// <summary>
        /// 处理闪烁请求
        /// </summary>
        private string HandleBlink(HttpListenerRequest request)
        {
            // 解析参数
            int times = -1;
            int intervalMs = 1000;

            string query = request.RawUrl;
            int queryIndex = query.IndexOf('?');
            if (queryIndex >= 0)
            {
                string queryString = query.Substring(queryIndex + 1);
                string[] pairs = queryString.Split('&');
                foreach (string pair in pairs)
                {
                    string[] kv = pair.Split('=');
                    if (kv.Length == 2)
                    {
                        if (kv[0] == "times")
                        {
                            int.TryParse(kv[1], out times);
                        }
                        else if (kv[0] == "interval")
                        {
                            int.TryParse(kv[1], out intervalMs);
                        }
                    }
                }
            }

            _lampService.StartBlinkingAsync(times, intervalMs);
            return CreateJsonResponse(true, "灯闪烁指令已发送", null);
        }

        /// <summary>
        /// 处理停止闪烁请求
        /// </summary>
        private string HandleStop()
        {
            _lampService.StopBlinking();
            return CreateJsonResponse(true, "灯已停止闪烁", null);
        }

        /// <summary>
        /// 创建 JSON 响应
        /// </summary>
        private string CreateJsonResponse(bool success, string message, object data)
        {
            // 手动构建 JSON（nanoFramework.Json 在某些情况下可能有限制）
            StringBuilder sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"success\":");
            sb.Append(success ? "true" : "false");
            sb.Append(",\"message\":\"");
            sb.Append(EscapeJson(message));
            sb.Append("\"");

            if (data != null)
            {
                sb.Append(",\"data\":");
                sb.Append(JsonConvert.SerializeObject(data));
            }
            else
            {
                sb.Append(",\"data\":null");
            }

            sb.Append("}");
            return sb.ToString();
        }

        /// <summary>
        /// 转义 JSON 字符串
        /// </summary>
        private string EscapeJson(string s)
        {
            if (string.IsNullOrEmpty(s))
                return "";
            
            return s.Replace("\\", "\\\\")
                    .Replace("\"", "\\\"")
                    .Replace("\n", "\\n")
                    .Replace("\r", "\\r")
                    .Replace("\t", "\\t");
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Stop();
        }
    }
}

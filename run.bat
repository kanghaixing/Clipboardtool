@echo off

:: 检查是否安装了 .NET 运行时
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo 未检测到 .NET 运行时，请先安装 .NET 8 运行时
    pause
    exit /b 1
)

echo 正在启动剪贴板工具...
echo 当前目录: %cd%
dir

dotnet run
if %errorlevel% neq 0 (
    echo 启动失败
    echo 错误代码: %errorlevel%
    pause
    exit /b 1
)

echo 应用程序已启动
pause
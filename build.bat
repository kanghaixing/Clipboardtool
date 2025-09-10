@echo off

:: 检查是否安装了 .NET SDK
dotnet --version >nul 2>&1
if %errorlevel% neq 0 (
    echo 未检测到 .NET SDK，请先安装 .NET 8 SDK
    pause
    exit /b 1
)

echo 当前目录: %cd%
dir

echo 正在编译项目...
dotnet build
if %errorlevel% neq 0 (
    echo 编译失败
    echo 错误代码: %errorlevel%
    pause
    exit /b 1
)

echo 编译成功！
echo.
echo 要运行应用程序，请执行以下命令：
echo dotnet run
pause
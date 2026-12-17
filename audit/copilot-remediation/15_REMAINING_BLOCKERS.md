# 14 & 15 — Interview Demo Guide & Remaining Blockers

## Before Launching the Updated UI
If an older `Mirror.App.exe` window is currently open (process `Mirror.App`), close it first and rebuild Release:
```powershell
dotnet build src\Mirror.App\Mirror.App.csproj -c Release --no-restore
```
Then launch with an isolated database:
```powershell
Start-Process -FilePath "D:\MIRROR\src\Mirror.App\bin\Release\net8.0-windows10.0.19041.0\win-x64\Mirror.App.exe" `
  -ArgumentList "--db-path", "$env:TEMP\mirror_demo.db" `
  -WorkingDirectory "D:\MIRROR\src\Mirror.App\bin\Release\net8.0-windows10.0.19041.0\win-x64"
```

## Optional Local LLM Model Setup (~398 MB)
`LLamaSharp 0.30.0` (`LLamaSharp.Backend.Cpu`) is wired and ready. To enable neural token generation on CPU, run:
```powershell
powershell -ExecutionPolicy Bypass -File scripts\download-copilot-model.ps1
```
(Downloads `qwen2.5-0.5b-instruct-q4_k_m.gguf`, Apache-2.0, ~398 MB, ~550–700 MB RAM.)

## Remaining Blockers
1. **Local GGUF weights not yet downloaded** (awaiting user approval for ~398 MB download).
2. **Physical Snapdragon NPU** unavailable on this x64 host.
3. **Previous `Mirror.App` process lock** prevented overwriting `Mirror.App.exe` during the final build until the open app window is closed.

<#
.SYNOPSIS
    Optional setup script to download Qwen2.5-0.5B-Instruct (Q4_K_M GGUF) for Mirror's local LLM runtime.
.DESCRIPTION
    Model: Qwen2.5-0.5B-Instruct-Q4_K_M.gguf (Apache-2.0)
    Size: ~398 MB | Expected RAM: ~550-700 MB | Runtime: LLamaSharp 0.30.0 (CPU x64/ARM64)
    After download, Mirror runs 100% offline with zero internet dependency.
#>
[CmdletBinding()]
param(
    [string]$TargetDir = (Join-Path $env:LOCALAPPDATA "Mirror\Models\Copilot"),
    [switch]$Force
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $TargetDir | Out-Null

$fileName = "qwen2.5-0.5b-instruct-q4_k_m.gguf"
$destPath = Join-Path $TargetDir $fileName
$url = "https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF/resolve/main/qwen2.5-0.5b-instruct-q4_k_m.gguf"

if ((Test-Path $destPath) -and (-not $Force)) {
    Write-Host "Model already installed at: $destPath" -ForegroundColor Green
    exit 0
}

Write-Host "Downloading $fileName (~398 MB, Apache-2.0) from Hugging Face..." -ForegroundColor Cyan
Write-Host "Target: $destPath" -ForegroundColor DarkGray
Invoke-WebRequest -Uri $url -OutFile $destPath -UseBasicParsing

$hash = (Get-FileHash -Path $destPath -Algorithm SHA256).Hash
$sizeMb = [math]::Round((Get-Item $destPath).Length / 1MB, 1)
Write-Host "Download complete ($sizeMb MB). SHA256: $hash" -ForegroundColor Green
Write-Host "Restart Mirror to automatically detect and use the local GGUF model offline." -ForegroundColor Cyan

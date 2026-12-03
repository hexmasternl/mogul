@echo off
rem ---------------------------------------------------------------------------
rem  Mogul auto-coder
rem
rem  Implements every OpenSpec change that is linked to an issue in the Ready
rem  lane of GitHub project #6 (hexmasternl/mogul), unattended, in a single
rem  worktree and branch (autocoder/session-xxxx) with one PR into development.
rem
rem  Usage:  auto-coder\claude.cmd [-DryRun] [-ShowTools] [-Model <model>] [--shutdown]
rem          -DryRun     list the Ready issues and their changes, then stop
rem          -ShowTools  also print every tool call Claude makes
rem          -Model      Claude model to use (default: Claude Code's default)
rem          --shutdown  shut the computer down (shutdown -s -t 60), but ONLY when
rem                      the session succeeds (all issues In review, PR opened)
rem
rem  Spending is capped at $100 (MaxBudgetUsd in autocoder.ps1).
rem ---------------------------------------------------------------------------
setlocal

where pwsh >nul 2>nul
if errorlevel 1 (
  echo [autocoder] ERROR   PowerShell 7 ^(pwsh^) is required: https://aka.ms/powershell
  exit /b 1
)

pwsh -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0autocoder.ps1" %*
exit /b %ERRORLEVEL%

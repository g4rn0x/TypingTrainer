@echo off
chcp 65001 >nul
title TypingTrainer Web Server

cd /d "%~dp0src\TypingTrainer.WebApi\bin\Debug\net10.0"
TypingTrainer.WebApi.exe


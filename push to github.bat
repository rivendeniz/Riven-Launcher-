@echo off
chcp 65001 >nul
setlocal EnableDelayedExpansion
cd /d "%~dp0"

set "REPO=https://github.com/rivendeniz/Riven-Launcher-.git"
set "BRANCH=main"

where git >nul 2>nul
if errorlevel 1 (
  echo [HATA] Git bulunamadi. https://git-scm.com adresinden kur, sonra tekrar calistir.
  pause
  exit /b 1
)

if not exist ".git" (
  echo [*] Git deposu olusturuluyor...
  git init -b %BRANCH%
  git remote add origin %REPO%
  echo [*] GitHub'daki mevcut gecmis aliniyor...
  git fetch origin
  if not errorlevel 1 (
    git rev-parse --verify origin/%BRANCH% >nul 2>nul
    if not errorlevel 1 git reset origin/%BRANCH%
  )
) else (
  git remote get-url origin >nul 2>nul
  if errorlevel 1 (git remote add origin %REPO%) else (git remote set-url origin %REPO%)
  git branch -M %BRANCH%
)

git config user.name >nul 2>nul || git config user.name "rivendeniz"
git config user.email >nul 2>nul || git config user.email "rivendeniz@users.noreply.github.com"

echo.
set "MSG="
set /p MSG=Commit mesaji (bos birakirsan "Guncelleme"): 
if "!MSG!"=="" set "MSG=Guncelleme"

git add -A
git diff --cached --quiet
if errorlevel 1 (
  git commit -m "!MSG!"
) else (
  echo [*] Commit edilecek yeni degisiklik yok, mevcut commitler gonderilecek.
)

echo.
echo [*] GitHub'a gonderiliyor...
git push -u origin %BRANCH%
if errorlevel 1 (
  echo.
  echo [!] Push basarisiz. Uzak depoda yeni commit varsa birlestirme deneniyor...
  git pull --rebase origin %BRANCH%
  if errorlevel 1 (
    echo [HATA] Otomatik birlestirme basarisiz. Cakisma varsa elle coz, sonra tekrar calistir.
    pause
    exit /b 1
  )
  git push -u origin %BRANCH%
  if errorlevel 1 (
    echo [HATA] Push yine basarisiz. GitHub girisini ^(Git Credential Manager penceresi / token^) kontrol et.
    pause
    exit /b 1
  )
)

echo.
echo [OK] Gonderildi: %REPO%
pause

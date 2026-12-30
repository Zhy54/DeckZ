<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.2.4/DeckZ-1.0.2.4-x64.zip) · [릴리스 노트](https://github.com/Zhy54/DeckZ/releases/tag/v1.0.2.4) · [버전 기록](changelog/README.md)

DeckZ는 Windows 데스크톱 런처입니다. 앱, 파일, 폴더, 웹사이트를 색상으로 구분한 탭과 그룹에 정리하고, 아이콘 그리드, 목록, 자유 배치, 검색으로 열 수 있습니다.

![검색창과 색상별 탭 아래에 앱과 폴더, 파일, 웹사이트를 격자로 배치한 홈 화면](docs/images/home-ko-KR.png)

이 예시에서는 자주 쓰는 앱과 함께 프로젝트 폴더, 주간 계획 파일, GitHub 링크를 홈 탭에 모았습니다.

[Window Shelf 1.1.4](https://github.com/Zhy54/window-shelf)와 함께 사용하면 사이드바의 시작 버튼을 왼쪽 클릭해 홈을 열고 오른쪽 클릭해 활성화된 Win+X 탭을 열 수 있어 두 앱을 함께 사용하는 것을 권장합니다.

일반 권한으로 실행하세요. 바깥쪽 `DeckZ.exe` 옆에 세 `.flag` 파일과 `app` 폴더를 그대로 두고 Window Shelf의 **Settings → Desktop**에서 이 실행 파일과 양쪽 버튼 동작을 지정하세요.

## 검색과 확대 비율

홈에서 `vivaldi`를 입력하면 다른 탭이나 그룹에 있는 Vivaldi도 찾을 수 있습니다. 대소문자를 구분하지 않고 이름, 설명, URL, 경로, 인수, 그룹 이름과 탭 이름을 검색합니다. `/^viv.*di$/` 같은 정규 표현식도 사용할 수 있습니다.

검색창 너비는 제목 표시줄의 남은 공간에 맞춰 바뀝니다. 창이 좁으면 검색 아이콘으로 별도의 검색 페이지를 열 수 있습니다. 각 결과에 탭 이름이 표시됩니다. Enter로 실행하고 Esc로 돌아갑니다. 왼쪽 아래에서 파일, 폴더, 웹사이트를 추가하고 오른쪽 아래에 `1.25` 또는 `125%`를 입력해 확대 비율을 바꿀 수 있습니다.

## 탭과 홈, 자유 배치

- 탭을 오른쪽 클릭해 닫아도 내용은 유지됩니다. 목차에서 탭으로 이동하거나 닫은 탭을 복원하세요. 숨긴 목차는 설정에서 다시 표시할 수 있습니다.
- 일반 탭을 오른쪽 클릭해 ‘홈으로 설정’을 선택하세요. 지정하지 않으면 표시된 첫 번째 일반 탭이 열립니다. 기본 배지나 직접 가져온 이미지를 사용할 수 있습니다.
- ‘자유 배치’에서 아이콘과 그룹을 빈 곳으로 끌면 위치가 저장됩니다. 빈 곳을 오른쪽 클릭해 현재 탭만 다시 정렬할 수 있습니다.

## 시작하기

Windows x64 ZIP을 모두 압축 해제한 후 바깥쪽의 `DeckZ.exe`를 실행하세요. 같은 위치에 있는 `app` 폴더를 함께 유지하세요. 트레이 아이콘이나 설정한 전역 단축키로 DeckZ를 열 수 있습니다. 버전을 바꾸기 전에 트레이에서 종료하세요. 기본 설정 폴더는 `%LOCALAPPDATA%\DeckZ\UserCache`입니다. 프로그램을 옮기면 바로 가기와 시작 프로그램 설정을 확인하세요.

## 주요 기능

- **탭과 보기** — 탭 보기 설정에서 아이콘 그리드와 목록을 전환하고 열 너비, 정렬, 글꼴, 글자와 아이콘 크기를 조절할 수 있습니다. 목록의 열 수는 창 너비에 따라 바뀝니다. 고급 설정에서 탭별 설정을 켤 수 있습니다.
- **창 크기와 실행 동작** — 행과 열에 맞춰 창 크기를 조절하고 창 크기를 최대 5개 저장할 수 있습니다. 항목을 실행한 뒤 DeckZ를 숨길지는 전체, 탭, 개별 항목 단위로 설정할 수 있습니다.
- **Win+X 탭** — 작업 스케줄러, 장치 관리자, 디스크 관리, 터미널 등의 도구를 열 수 있습니다. 새 프로필에서는 Win+Alt+Z로 DeckZ를, Win+Alt+X로 활성화된 Win+X 탭을, Win+Alt+S로 Windows 검색을 엽니다. 설정에서 단축키를 변경하고 제거한 항목을 복원할 수 있습니다. 기본 순서로 복원할 때 직접 추가한 항목은 맨 끝에 남습니다.

  ![작업 관리자, 터미널, 장치 관리자 등 Windows 도구를 세 열로 배치한 Win+X 탭](docs/images/winx-ko-KR.png)

- **Windows 버튼** — 계정, Windows 설정, 시스템 검색, 전원 버튼을 각각 표시할 수 있습니다. 계정 이름과 사진은 직접 바꿀 수 있습니다.
- **일괄 편집과 백업** — **Ctrl+Shift+E**로 일괄 편집을 엽니다. **Ctrl+S**는 필터로 숨겨진 항목을 포함한 모든 변경 초안을 저장합니다. 백업 설정은 자동 및 수동 백업, `.slauncherbackup` 가져오기와 내보내기를 지원합니다. 복원 후 트레이에서 종료한 뒤 다시 실행하세요.

## 소스에서 빌드

Windows x64, .NET 8 SDK, Windows SDK, Python 3.10 이상이 필요합니다. 패키지 출력에는 새 디렉터리를 지정하세요.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

DeckZ는 Zhy54가 관리하는 SLauncher-ChS 기반 프로젝트입니다. 추가 번역에는 AI를 사용했습니다.

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** → [Tabbed Start](https://github.com/Zhy54/Tabbed.Start)

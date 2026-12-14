<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.1/DeckZ-1.0.0.1-x64.zip) · [버전 기록](changelog/README.md) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

DeckZ는 앱, 폴더, 웹사이트를 탭으로 정리하고 검색할 수 있는 Windows용 런처입니다. 편집기, 터미널, 프로젝트 폴더를 한 탭에 모아 두면 작업을 시작할 때 차례로 열 수 있습니다.

## 프로젝트 계보

DeckZ는 [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS)에서 독립한 MIT 라이선스 프로젝트로 Zhy54가 관리합니다. 그리드, 검색, 그룹 기능은 Apollo199999999의 [LauncherX](https://github.com/Apollo199999999/LauncherX)에서, 색상 탭과 언어 전환 기능은 SIRIZ의 [SLauncher](https://github.com/siriz/SLauncher)에서 이어받았습니다.

## 주요 기능

### 항목 정리와 실행

- 용도에 따라 탭 색상을 지정하고 관련 항목을 드래그해 그룹으로 묶을 수 있습니다. 항목에 마우스를 올리면 설명이 표시되고, 설명이 비어 있으면 링크가 표시됩니다. 편집 창의 크기를 조절할 수 있으며 긴 링크와 실행 인수는 자동으로 줄 바꿈됩니다.
- 항목을 실행한 후 최소화할지와 창을 닫을 때 작업 표시줄에 남길지를 따로 설정할 수 있습니다. 마우스 가운데 버튼이나 우클릭 메뉴를 사용하면 이번 실행에만 최소화 설정을 반대로 적용할 수 있습니다.
- 제목 표시줄의 핀을 클릭하면 창이 항상 위에 표시됩니다. 핀 머리가 회색으로 채워지면 고정된 상태입니다. DeckZ를 다시 실행하면 기존 창이 나타납니다. 설정 창은 기본 창과 같은 모니터에서 열립니다.

### 창 크기

**창 크기를 최대 5개까지 저장할 수 있습니다.** 일반 창에서 크기를 조정하고 확대 슬라이더 옆의 저장 버튼을 누르면 첫 번째 빈칸에 저장됩니다. 번호를 클릭하면 창 위치와 아이콘 배율을 유지하면서 너비와 높이를 복원합니다.

- 번호를 약 0.4초간 누른 뒤 빈칸으로 끌면 이동하고 다른 번호로 끌면 서로 자리를 바꿉니다. 빈칸이 없으면 번호를 우클릭해 하나를 삭제한 뒤 저장하세요.
- 번호를 우클릭하고 **프리셋 잠금**을 선택하면 삭제나 이동을 막을 수 있습니다.
- 저장 버튼 옆 자물쇠를 누르면 창 크기 조절, 최대화, 전체 화면 전환과 프리셋 적용이 비활성화됩니다. 다시 누르면 잠금이 해제됩니다.

### 그리드와 글꼴

왼쪽 정렬, 가운데 정렬 또는 양쪽 여백을 맞추는 고정 열을 선택할 수 있습니다. 고정 열에서는 마지막 행도 위쪽 행과 열이 맞습니다. 창 너비에 따라 타일 폭을 조금 줄여 한 열을 더 표시하고, 드래그 방향을 바꿀 때 열 수가 자주 바뀌지 않도록 합니다.

타일 너비는 80~240(기본값 120), 글자 크기는 10~24 범위에서 조정할 수 있으며 글꼴도 선택할 수 있습니다. 하단 슬라이더로 아이콘 배율을 조절합니다.

## 사용 및 이전

**처음 실행할 때** ZIP 전체를 풀고 `app` 폴더 옆의 `DeckZ.exe`를 실행하세요. Windows 시작 시 자동 실행은 기본적으로 꺼져 있습니다.

**업데이트할 때** 트레이에서 DeckZ를 종료한 후 새 폴더에 ZIP을 풀고 실행하세요. `%LOCALAPPDATA%\DeckZ\UserCache`의 설정을 불러옵니다. 경로가 바뀌면 바로 가기와 자동 시작 설정을 확인하세요.

**SLauncher-ChS에서 이전할 때** SLauncher-ChS에서 `.slauncherbackup`을 내보낸 뒤 종료하세요. DeckZ 설정에서 신뢰할 수 있는 백업을 가져온 다음 트레이에서 종료하고 다시 실행하세요. 현재 설정은 교체되며 이전 설정은 같은 위치의 `UserCache.previous-*` 폴더에 남습니다. 외부 파일의 경로를 유지하고 두 런처를 함께 사용할 때는 서로 다른 전역 단축키를 지정하세요.

**웹사이트 아이콘** 설정의 캐시 위치에서 **폴더 변경**을 선택하면 지정한 폴더의 `DeckZ.FaviconCache`에 아이콘을 복사하고 원본을 보존합니다. 기본 위치로 복원할 수도 있습니다. 캐시를 지우면 전용 폴더 바로 아래의 PNG 파일이 삭제되므로 다른 이미지는 보관하지 마세요.

## 번역 안내

중국어 간체와 새 영어 문구 작성에 AI를 활용했습니다. 일본어와 한국어는 기존 번역을 유지하고 추가 및 수정한 항목에 AI 번역을 사용했습니다. 아직 원어민 전체 검수를 거치지 않았습니다. 네 언어별로 리소스 키 218개와 서식 자리표시자, 파일 필터를 대조했습니다.

## 빌드

Windows x64, .NET 8 SDK, Windows SDK, Python 3.10 이상이 필요합니다. 출력 경로는 새 폴더로 지정하세요.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)

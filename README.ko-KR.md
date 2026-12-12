<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.0

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.0/DeckZ-1.0.0.0-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

Zhy54가 관리하는 Windows용 런처입니다. 창을 맨 위에 고정하면 앱을 여러 개 연달아 실행할 수 있습니다.

## 프로젝트 계보

Apollo199999999의 LauncherX에서 그리드, 검색, 그룹 기능을 가져왔습니다. 직접 기반이 된 SIRIZ의 SLauncher는 색상 탭과 언어 전환 기능을 추가했습니다. DeckZ는 제가 관리하던 SLauncher-ChS에서 독립한 MIT 라이선스 프로젝트입니다.

## DeckZ의 추가 기능

- 실행 후 최소화 여부와 창을 닫을 때 작업 표시줄에 남길지 여부를 따로 설정합니다. 마우스 가운데 버튼을 누르면 이번 실행에만 반대로 적용됩니다. 오른쪽 클릭 메뉴에서도 동작을 확인할 수 있습니다.
- 최소화 버튼 왼쪽의 핀 머리가 회색으로 채워지면 창이 항상 위에 표시됩니다. Windows 시작 시 자동 실행은 직접 켜야 합니다.
- 왼쪽 및 가운데 정렬에 더해 양쪽 여백을 맞춘 고정 열을 선택할 수 있습니다. 타일 너비(80~240, 기본값 120), 글꼴과 글자 크기(10~24)를 조정합니다.
- 마우스를 올리면 설명이 표시되며 설명이 비어 있으면 링크가 표시됩니다. 편집 창 크기를 조절할 수 있고 긴 링크와 실행 인수는 자동으로 줄 바꿈됩니다.

## 사용 및 이전

ZIP 전체를 풀고 `app` 폴더 옆의 `DeckZ.exe`를 실행합니다. 다시 실행하면 기존 창이 나타납니다. 데이터는 `%LOCALAPPDATA%\DeckZ\UserCache`에 저장됩니다. SLauncher-ChS에서 `.slauncherbackup`을 내보낸 뒤 종료하고 DeckZ 설정에서 신뢰할 수 있는 백업을 가져옵니다. DeckZ를 완전히 종료한 뒤 다시 실행하세요. 이전 설정은 `UserCache.previous-*`에 남습니다. 외부 파일 경로를 유지하고 두 런처를 함께 쓸 때는 서로 다른 단축키를 지정하세요.

## 번역 안내

중국어 간체와 새 영어 문구 작성에 AI를 활용했습니다. 일본어와 한국어는 기존 번역을 유지하고 추가 및 수정한 항목에 AI 번역을 사용했습니다. 아직 원어민 전체 검수를 거치지 않았습니다. 네 언어별로 리소스 키 194개와 서식 자리표시자, 파일 필터를 대조했습니다.

## 빌드

Windows x64, .NET 8 SDK, Windows SDK, Python 3.10 이상이 필요합니다. 출력 경로는 새 폴더로 지정하세요.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)

<img src="DeckZ/Resources/icon.png" width="96" alt="DeckZ">

# DeckZ 1.0.0.1

[简体中文](README.md) · [English](README.en.md) · [日本語](README.ja-JP.md) · [한국어](README.ko-KR.md)

[Windows x64 · ZIP](https://github.com/Zhy54/DeckZ/releases/download/v1.0.0.1/DeckZ-1.0.0.1-x64.zip) · [Releases](https://github.com/Zhy54/DeckZ/releases) · [MIT](LICENSE)

Zhy54가 관리하는 Windows용 런처입니다. 창을 맨 위에 고정하면 앱을 여러 개 연달아 실행할 수 있습니다.

## 1.0.0.1 변경 사항

창 크기를 조정한 후 확대 슬라이더 옆의 저장 버튼을 누르세요. 다른 크기도 저장하면 번호를 클릭해 창 위치와 아이콘 배율을 유지하면서 크기를 바꿀 수 있습니다.

- **창 크기 5개 저장**. 첫 번째 빈칸부터 채웁니다. 번호를 약 0.4초간 누른 뒤 끌어 이동하거나 자리를 바꿀 수 있습니다. 우클릭하면 삭제하거나 잠글 수 있습니다. 다섯 칸이 모두 차면 먼저 한 칸을 비우세요.
- **두 가지 잠금**. 프리셋을 잠그면 삭제하거나 이동할 수 없습니다. 저장 버튼 옆 자물쇠로 창을 잠그면 크기 조절, 최대화, 전체 화면 전환과 프리셋 적용이 비활성화됩니다.
- **고정 열**. 한 열을 더 표시할 때 타일 너비를 조금 줄이고, 드래그 방향을 바꿀 때 열 수가 자주 바뀌지 않도록 했습니다.
- **화면 표시**. 설정 창이 기본 창과 같은 모니터에서 열립니다. 다크 모드에서 선택하지 않은 탭의 가독성을 높이고 설정 화면의 여백과 선택 상자 너비를 조정했습니다. 추가 버튼 세 개의 모양을 통일하고 앱 정보에 벡터 아이콘을 적용했습니다.
- **웹사이트 아이콘**. 캐시 위치에서 폴더를 변경하면 선택한 위치의 `DeckZ.FaviconCache`에 아이콘을 복사하고 원본을 보존합니다. 기본 위치로 복원할 수도 있습니다. 캐시를 지우면 전용 폴더 바로 아래의 PNG 파일이 삭제되므로 다른 이미지는 보관하지 마세요.

숨겨진 이스터 에그도 있습니다.

1.0.0.0에서 업데이트하려면 트레이에서 종료한 후 새 폴더에 ZIP 전체를 풀고 실행하세요. 기존 설정이 유지됩니다. 경로가 바뀌면 바로 가기와 자동 시작 설정을 확인하세요.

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

중국어 간체와 새 영어 문구 작성에 AI를 활용했습니다. 일본어와 한국어는 기존 번역을 유지하고 추가 및 수정한 항목에 AI 번역을 사용했습니다. 아직 원어민 전체 검수를 거치지 않았습니다. 네 언어별로 리소스 키 218개와 서식 자리표시자, 파일 필터를 대조했습니다.

## 빌드

Windows x64, .NET 8 SDK, Windows SDK, Python 3.10 이상이 필요합니다. 출력 경로는 새 폴더로 지정하세요.

```powershell
dotnet build DeckZ/DeckZ.csproj -c Release -p:Platform=x64
python Packaging/compact.py DeckZ/bin/x64/Release/net8.0-windows10.0.22621.0/win-x64 dist/DeckZ
```

[LauncherX](https://github.com/Apollo199999999/LauncherX) → [SLauncher](https://github.com/siriz/SLauncher/tree/3a4f79e822fa051e1faa0cda6abb98b574ecc25a) → [SLauncher-ChS](https://github.com/Zhy54/SLauncher-ChS) → **DeckZ** · [Notices](NOTICE.txt)

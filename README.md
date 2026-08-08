# sqlserver

## SnapClip

윈도우 작업표시줄에 상주하며 단축키/트레이 클릭 한 번으로 화면 영역을 캡처해
바로 `Ctrl+V`로 붙여넣을 수 있는 초경량 스냅샷 프로그램입니다.

### 주요 기능
- 트레이 아이콘 상주 (별도 메인 창 없음)
- 단축키(기본 `Ctrl+Alt+S`)로 영역 캡처 모드 진입, 트레이 아이콘 클릭으로도 가능
- 드래그로 영역 지정 → 즉시 클립보드에 이미지로 복사 (파일 저장 없음, 최소 기능)
- 트레이 메뉴 "단축키 변경"에서 원하는 키 조합으로 재설정 가능 (`%AppData%\SnapClip\settings.json`에 저장)
- ESC로 캡처 취소, 멀티모니터 지원

### 요구 사항
- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### 빌드 및 실행
```powershell
cd src/SnapClip
dotnet run
```

### 배포용 단일 실행 파일 빌드 (선택)
```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

### 프로젝트 구조
```
src/SnapClip/
  Program.cs              진입점, 중복 실행 방지
  TrayApplicationContext.cs  트레이 아이콘 + 메뉴 + 단축키 등록
  CaptureOverlayForm.cs   전체화면 오버레이, 영역 드래그 선택, 클립보드 복사
  HotkeyWindow.cs         전역 단축키(WM_HOTKEY) 수신용 메시지 전용 창
  HotkeyCaptureForm.cs    단축키 변경 시 새 조합을 입력받는 작은 다이얼로그
  HotkeySettings.cs       단축키 설정 로드/저장 (JSON)
  NativeMethods.cs        Win32 P/Invoke 선언
```

> 참고: 이 저장소는 Linux 기반 원격 세션에서 작업되었기 때문에 실제 빌드/실행
> 검증은 Windows 환경에서 진행해야 합니다.

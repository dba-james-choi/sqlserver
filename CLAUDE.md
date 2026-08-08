# sqlserver

## 현재 상태
`src/SnapClip`에 Windows용 초경량 영역 스냅샷 트레이 프로그램(SnapClip)이 있습니다.
(2026-08-08 기준)

## 작업 브랜치
- 개발 브랜치: `claude/windows-screenshot-program-g2smn5`

## 프로젝트 구조
- `src/SnapClip/` — .NET 8 WinForms 프로젝트 (트레이 상주, 단축키 캡처, 클립보드 복사)
  - `Program.cs` — 진입점, 중복 실행 방지(Mutex)
  - `TrayApplicationContext.cs` — 트레이 아이콘/컨텍스트 메뉴, 단축키 등록·해제
  - `CaptureOverlayForm.cs` — 전체 가상화면 오버레이, 드래그 영역 선택, `Clipboard.SetImage`
  - `HotkeyWindow.cs` — `RegisterHotKey`/`WM_HOTKEY` 수신용 메시지 전용 창
  - `HotkeyCaptureForm.cs` — 단축키 변경용 소형 다이얼로그
  - `HotkeySettings.cs` — 단축키 설정 JSON 로드/저장 (`%AppData%\SnapClip\settings.json`)
  - `NativeMethods.cs` — Win32 P/Invoke 선언

## 빌드/테스트 명령어
```powershell
cd src/SnapClip
dotnet run              # 실행
dotnet build            # 빌드만
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true  # 배포용 단일 exe
```
- Windows 10/11 + .NET 8 SDK 필요. WinForms 앱이라 Linux 원격 세션에서는 실행/테스트 불가 — 실제 동작 확인은 Windows 로컬 환경에서 진행해야 함.
- 자동화된 테스트는 아직 없음(수동 UI 확인 위주).

## 아키텍처 개요
- 메인 창 없이 `ApplicationContext` 기반으로 트레이 아이콘만 상주.
- 전역 단축키는 `NativeWindow`를 상속한 메시지 전용 창에서 `WM_HOTKEY`를 받아 처리.
- 캡처 시 가상화면 전체를 덮는 반투명 오버레이 폼을 띄우고, 마우스 드래그로 영역을 지정한 뒤
  오버레이를 숨기고 `Graphics.CopyFromScreen`으로 해당 영역만 캡처, `Clipboard.SetImage`로 복사.
- 파일 저장 없이 클립보드 전용으로 동작(요구사항: 매우 가볍고 기본 기능만).

## 메모
- 단축키 커스터마이징 UI 추가 시 `HotkeyCaptureForm`/`HotkeySettings` 참고.
- 멀티모니터는 `SystemInformation.VirtualScreen` 기준으로 지원하되, DPI는 System 단위로 통일(앱 매니페스트 `dpiAwareness=System`)해 좌표 계산을 단순화함. 모니터별 DPI가 크게 다른 환경에서는 스케일링이 다소 흐릿할 수 있음(추후 Per-Monitor V2로 개선 가능).

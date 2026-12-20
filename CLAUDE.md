# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 응답 언어 — 한국어

사용자에게 하는 모든 응답은 **한국어**로 작성한다. 코드, 커밋 메시지, 코드 주석은 영어를 유지한다.

## 저장소의 목적 — Avalonia iOS 검증용

이 저장소는 **Avalonia로 iOS 앱을 새로 만들 수 있는지 검증**하는 곳이다 (AgentZeroLite 변환 아님, 신규 작성).
최종 목표는 App Store 출시: 시뮬레이터 → 실기기 → TestFlight → App Store 순으로 검증한다.

## 기술 스택

- **UI: Avalonia 12 + AXAML (선언형 UI)**. 채택 사유는 *AXAML로 UI를 일괄 정의*하는 것 — 화면은 AXAML + 스타일/리소스로
  정의하고, 코드비하인드에서 UI를 조립하지 않는다. MVVM(CommunityToolkit.Mvvm 등)으로 로직 분리.
- **SDK: .NET 10 (LTS)**. iOS 타깃 `net10.0-ios` — Avalonia.iOS의 최소 요구도 .NET 10. .NET 11은 사용자가 요청할 때만.
- 워크로드는 **`ios`** (MAUI 워크로드 불필요). Swift/SwiftUI 네이티브 프로젝트, MAUI 프로젝트를 만들지 않는다.
- 폰 특수 기능(카메라, 알림, 센서 등)은 Avalonia 밖에서 **.NET for iOS 네이티브 바인딩**으로 별도 구현하고
  인터페이스 뒤에 숨긴다 (공유 프로젝트는 플랫폼 독립 유지).
- IDE: Rider 또는 CLI. Xcode는 iOS SDK·시뮬레이터·서명 도구 제공용으로 필수.

### 지속 체크사항 — 모바일 반응성

UI 작업마다 확인한다:
- 화면 크기/회전 대응 (iPhone SE ~ Pro Max, iPad), 고정 크기 대신 Grid·비율·`ContainerQuery` 등 반응형 레이아웃
- Safe Area(노치·홈 인디케이터) 처리
- 터치 타깃 최소 44pt, 소프트 키보드가 입력란을 가리지 않는지
- 스크롤·전환 성능 (실기기에서 확인)
- iOS 관례(뒤로가기 스와이프, 내비게이션) 와의 괴리 기록

## ⚠️ Xcode ↔ .NET iOS 워크로드 버전 짝맞추기

.NET for iOS 워크로드는 **특정 Xcode 버전에 묶여 있다** (Avalonia도 동일). Xcode를 올리면 워크로드도 맞춰 올린다.
- 짝 확인: <https://github.com/dotnet/macios/releases>, <https://whichversionofxcodeformaui.com/>
- `ValidateXcodeVersion=false` 같은 검사 우회 금지. Xcode 자동 업데이트 주의.
- Xcode 27 이후 iOS는 Scene 라이프사이클 필요 → Avalonia 12가 지원. 실행 즉시 크래시면 여기부터 의심.

환경 상세·설치 절차: [Docs/ENV-SETUP.md](Docs/ENV-SETUP.md) · 라이선스: [Docs/LICENSE-NOTES.md](Docs/LICENSE-NOTES.md)

## 현재 고정된 툴체인 (2026-12-20)

| 구성 | 버전 | 비고 |
|---|---|---|
| Xcode | 26.3 (17C529), iOS SDK 26.2 | macOS 15.6에서 받을 수 있는 최신 |
| .NET SDK | **10.0.202** (`global.json`, rollForward disable) | 10.0.405는 Xcode 27용이라 쓰지 않음 |
| ios 워크로드 | 26.2.10233 (워크로드 세트 10.0.202) | dotnet/macios 릴리스 노트상 "Xcode 26.3 required" |
| Avalonia | 12.2.2 (`Directory.Packages.props` 중앙 관리) | 버전은 모든 Avalonia 패키지 동일 유지 |
| 시뮬레이터 런타임 | iOS 26.3.1 | |

App Store 제출 조건(2026-04-28부터 iOS 26 SDK)은 충족. iOS 27 SDK가 필수가 되면 macOS 업그레이드 → Xcode 27 →
SDK 10.0.4xx + 짝 맞는 워크로드로 함께 올린다.

## 프로젝트 구조

- `IosApp1/` — 공유 프로젝트 (`net10.0`): AXAML 뷰, ViewModel (CommunityToolkit.Mvvm). 메인 뷰는 NavigationPage.
  - 홈 = **UI Playground 메뉴** (`Views/HomeView.axaml`). 샘플 = `Samples/*.axaml` 한 화면씩,
    등록은 `Samples/SampleCatalog.cs`에 한 줄 추가. 샘플 VM은 `ViewModels/SampleViewModels.cs`.
  - 공통 스타일/테마 색(라이트·다크) = `Styles/Playground.axaml` (`Border.group`, `Button.card`, `TextBlock.caption` 등).
    폰트(Inter)에 없는 기호(⌨ ≡ ▦ 등)는 "?"로 깨지므로 아이콘엔 쓰지 않는다.
  - 현재 샘플: **a2ui(첫 메뉴)**, buttons, inputs, list, tabs, carousel, drawer, feedback, layout
  - `A2ui/` — 자체 A2UI v1.0 렌더러 (Avalonia용은 공식/커뮤니티 모두 없음). 조사·설계: [Docs/A2UI-RESEARCH.md](Docs/A2UI-RESEARCH.md)
    - `A2uiSurface`(메시지 처리·컴포넌트 맵·데이터모델) → 노드 VM 트리(`A2uiNodes.cs`) → **컴포넌트별 DataTemplate은
      `A2uiSurfaceView.axaml`** (외형은 AXAML에서 정의). 레이아웃은 `A2uiFlexPanel`(justify/align/weight).
    - 예제 JSON = 공식 basic catalog 원본 복사 `Assets/A2ui/*.json` (Apache-2.0, NOTICE.md). 예제 추가 = 파일 복사 +
      `A2uiSampleViewModel.Keys`에 키 추가. 딥링크: `SIMCTL_CHILD_A2UI_EXAMPLE=login-form` (PLAYGROUND_SAMPLE=a2ui와 함께)
    - Debug 자동화 훅(터치 없이 동작 검증): `SIMCTL_CHILD_A2UI_INPUT="email_field=a@b.co;password_field=secret123"`
      (TextField/CheckBox/Slider를 컴포넌트 id로 입력), `SIMCTL_CHILD_A2UI_TAP=login_btn` (Button action 실행)
  - README 스크린샷 = `Docs/screenshots/` (sips -Z 900로 축소). UI 바꾸면 같은 딥링크로 다시 찍어 갱신
- `IosApp1.iOS/` — iOS 헤드 (`net10.0-ios`, 최소 iOS 15.0)
- `IosApp1.Desktop/` — 데스크톱 헤드: 같은 AXAML을 맥에서 빠르게 확인하는 용도
- Android/Browser 헤드는 템플릿에서 생성됐으나 제거함

## Build & run

검증 완료 (2026-12-20): iPhone 17 Pro 시뮬레이터(iOS 26.3.1)에서 실행 성공, Dynamic Island 아래로 Safe Area 정상.

```bash
# 시뮬레이터: 부팅 → 빌드 → 설치/실행  (-t:Run 은 빌드를 먼저 끝내야 하고, 시뮬레이터가 부팅돼 있어야 함)
U=C1BF93DA-F4A1-41EB-A6A6-484602459ECD   # iPhone 17 Pro
xcrun simctl boot $U; open -a Simulator; xcrun simctl bootstatus $U -b
dotnet build IosApp1.iOS -f net10.0-ios
xcrun simctl install $U IosApp1.iOS/bin/Debug/net10.0-ios/iossimulator-arm64/IosApp1.iOS.app
xcrun simctl launch $U companyName.IosApp1
xcrun simctl io $U screenshot shot.png    # 화면 확인

# 특정 샘플로 바로 진입 (Debug 전용 딥링크 — 탭 없이 화면 검증용, MainView.axaml.cs)
SIMCTL_CHILD_PLAYGROUND_SAMPLE=inputs xcrun simctl launch $U companyName.IosApp1
xcrun simctl ui $U appearance dark       # 다크 모드 확인 (light 로 복귀)

# ⚠️ 실행 즉시 종료 + 콘솔에 "Failed to load AOT module ... out of date" → 증분 빌드 잔재.
#    rm -rf IosApp1.iOS/bin IosApp1.iOS/obj IosApp1/bin IosApp1/obj 후 재빌드·재설치(uninstall 먼저)
# 크래시 원인 보기: xcrun simctl launch --console-pty $U companyName.IosApp1

# 또는 (빌드 후) mlaunch 경유
dotnet build IosApp1.iOS -t:Run -f net10.0-ios

# 특정 시뮬레이터 지정 (UDID: `xcrun simctl list devices available`)
dotnet build IosApp1.iOS -t:Run -f net10.0-ios -p:_DeviceName=:v2:udid=<UDID>

# 실기기 (개발자 모드 ON, USB 연결)
dotnet build IosApp1.iOS -t:Run -f net10.0-ios -p:RuntimeIdentifier=ios-arm64

# 데스크톱 헤드로 빠른 UI 확인 (같은 AXAML)
dotnet run --project IosApp1.Desktop

# App Store / TestFlight 업로드용 IPA
dotnet publish IosApp1.iOS -f net10.0-ios -c Release -p:ArchiveOnBuild=true \
  -p:CodesignKey="Apple Distribution: sang man park (HA39FQRUZG)" \
  -p:CodesignProvision="<App Store 프로비저닝 프로파일 이름>"
```

## 남은 TODO (출시 전)

- Bundle ID가 템플릿 기본값 `companyName.IosApp1` → 실제 ID로 변경 (`IosApp1.iOS/Info.plist`) 후 developer.apple.com에 등록
- ~~ViewLocator 리플렉션(IL2026)~~ → 명시적 switch 매핑으로 교체 완료. 남은 경고 3개(DiagnosticsSupport,
  RecyclableMemoryStream)는 Debug 전용 개발도구 쪽이라 Release에선 사라지는지 확인.
- 플레이그라운드: Drawer 열림 상태·Modal·Toast·Pull-to-refresh 등 **터치가 필요한 동작은 아직 사람이 직접 확인해야 함**
  (딥링크로는 첫 화면까지만 자동 검증됨)
- 실기기 실행 → TestFlight 업로드 검증

## 서명 / 계정

- Apple Developer Team ID: **HA39FQRUZG** (macOS 앱 출시 때 쓰던 계정과 동일)
- 키체인에 `Apple Distribution` 인증서 있음 → iOS App Store 배포에 그대로 사용.
- `Apple Development` 인증서·iOS 프로비저닝 프로파일은 아직 없음 → Xcode에서 계정 로그인 후 생성.

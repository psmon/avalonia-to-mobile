# Avalonia to Mobile

Avalonia 12 + AXAML(선언형 UI)로 **모바일 앱을 새로 만들 수 있는지** 검증하는 공개 실험 저장소입니다.
iOS를 먼저 끝까지(시뮬레이터 → 실기기 → TestFlight → App Store) 검증하고, 이어서 Android(AOS)를 다룰 예정입니다.

- UI: Avalonia 12.2 + AXAML, MVVM (CommunityToolkit.Mvvm)
- SDK: .NET 10 (`global.json` 고정), iOS 타깃 `net10.0-ios` (`ios` 워크로드, MAUI 미사용)
- 툴체인: Xcode 26.3 / iOS SDK 26.2 — Xcode와 .NET iOS 워크로드 버전 짝맞추기는 [CLAUDE.md](CLAUDE.md) 참고

## UI Playground

앱 홈은 샘플 메뉴입니다. 각 샘플은 AXAML 한 화면입니다.

| 샘플 | 내용 |
|---|---|
| **AI UI (A2UI)** | 구글 [A2UI](https://github.com/a2ui-project/a2ui) v1.0 JSON을 Avalonia 컨트롤로 렌더링하는 자체 렌더러 (아래 참고) |
| Buttons & Text | 버튼 종류, 44pt 터치 타깃, 타입 스케일 |
| Inputs & Keyboard | 키보드 타입(TextInputOptions), 스위치, 슬라이더, 피커 |
| List & Pull to Refresh | 200행 가상화 리스트 + RefreshContainer |
| Tab Bar / Carousel / Drawer | TabbedPage, CarouselPage, DrawerPage |
| Feedback & Sheets | 진행률, 플라이아웃, 토스트, 모달 시트 |
| Layout, Safe Area & Theme | Safe Area, ContainerQuery 반응형 그리드, 다크 모드 |

### A2UI 렌더러

AI 에이전트가 "무엇을 보여줄지"를 JSON으로 보내면, 앱이 자기 네이티브 컨트롤로 "어떻게 보일지"를 정합니다.
Avalonia용 렌더러는 공식/커뮤니티 모두 없어 직접 작성했습니다 (`IosApp1/A2ui/`).
컴포넌트별 외형은 `A2uiSurfaceView.axaml`의 DataTemplate으로 정의합니다. 조사·설계·현황: [Docs/A2UI-RESEARCH.md](Docs/A2UI-RESEARCH.md)

## 빌드 & 실행

```bash
dotnet run --project IosApp1.Desktop              # 데스크톱에서 같은 AXAML 빠르게 확인
dotnet build IosApp1.iOS -f net10.0-ios           # iOS 시뮬레이터 빌드 (설치/실행 절차는 CLAUDE.md)
```

환경 구성: [Docs/ENV-SETUP.md](Docs/ENV-SETUP.md) · 라이선스 메모: [Docs/LICENSE-NOTES.md](Docs/LICENSE-NOTES.md)

## 서드파티

- Avalonia (MIT), CommunityToolkit.Mvvm (MIT)
- `IosApp1/Assets/A2ui/*.json`: A2UI basic catalog 예제 (Apache-2.0, [NOTICE](IosApp1/Assets/A2ui/NOTICE.md))
- 아이콘 경로: Material Icons (Apache-2.0)

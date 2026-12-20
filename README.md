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

## 스크린샷 (iPhone 17 Pro 시뮬레이터, iOS 26.3)

### AI UI (A2UI) — JSON이 네이티브 컨트롤로

공식 A2UI basic catalog 예제 JSON을 수정 없이 그대로 렌더링한 결과입니다. 날짜·통화는 기기 로케일(ko-KR)을 따릅니다.

<table>
<tr><td align="center"><img src="Docs/screenshots/a2ui-flight-status.png" width="200"><br><sub>Flight Status — formatDate, spaceBetween</sub></td><td align="center"><img src="Docs/screenshots/a2ui-product-card.png" width="200"><br><sub>Product Card — Image, formatCurrency, pluralize</sub></td><td align="center"><img src="Docs/screenshots/a2ui-recipe-card.png" width="200"><br><sub>Recipe Card — Tabs, Icon</sub></td></tr>
<tr><td align="center"><img src="Docs/screenshots/a2ui-coffee-order.png" width="200"><br><sub>Coffee Order — 템플릿 children(데이터 배열)</sub></td><td align="center"><img src="Docs/screenshots/a2ui-weather-current.png" width="200"><br><sub>Weather — formatString 템플릿</sub></td><td align="center"><img src="Docs/screenshots/a2ui-music-player.png" width="200"><br><sub>Music Player — Slider, 아이콘 버튼</sub></td></tr>
<tr><td align="center"><img src="Docs/screenshots/a2ui-task-card.png" width="200"><br><sub>Task Card — CheckBox, DateTimeInput</sub></td><td align="center"><img src="Docs/screenshots/a2ui-login-form.png" width="200"><br><sub>Login Form — TextField, @checks</sub></td><td align="center"><img src="Docs/screenshots/a2ui-recipe-card-dark.png" width="200"><br><sub>다크 모드 (같은 JSON)</sub></td></tr>
</table>

#### 동작: 양방향 바인딩 · 검증 · action 회신

<table>
<tr><td align="center"><img src="Docs/screenshots/a2ui-login-invalid.png" width="200"><br><sub>입력 검증: @checks 실패 → 오류 표시, Sign in 비활성</sub></td><td align="center"><img src="Docs/screenshots/a2ui-login-action.png" width="200"><br><sub>검증 통과 → Sign in 활성, 탭 시 action 송신</sub></td><td align="center"><img src="Docs/screenshots/a2ui-coffee-action.png" width="200"><br><sub>Purchase 탭 → agent로 가는 action JSON</sub></td></tr>
</table>

<sub>※ 위 3장은 Debug 전용 자동화 훅(`A2UI_INPUT`, `A2UI_TAP`)으로 입력·탭을 재현해 촬영 — 실제 노드 코드 경로를 그대로 탑니다.</sub>

### UI Playground

<table>
<tr><td align="center"><img src="Docs/screenshots/home.png" width="200"><br><sub>홈 — UI Playground 메뉴</sub></td><td align="center"><img src="Docs/screenshots/sample-buttons.png" width="200"><br><sub>Buttons & Text</sub></td><td align="center"><img src="Docs/screenshots/sample-inputs.png" width="200"><br><sub>Inputs & Keyboard</sub></td></tr>
<tr><td align="center"><img src="Docs/screenshots/sample-list.png" width="200"><br><sub>List & Pull to Refresh</sub></td><td align="center"><img src="Docs/screenshots/sample-tabs.png" width="200"><br><sub>Tab Bar</sub></td><td align="center"><img src="Docs/screenshots/sample-carousel.png" width="200"><br><sub>Carousel / Onboarding</sub></td></tr>
<tr><td align="center"><img src="Docs/screenshots/sample-drawer.png" width="200"><br><sub>Drawer Menu</sub></td><td align="center"><img src="Docs/screenshots/sample-feedback.png" width="200"><br><sub>Feedback & Sheets</sub></td><td align="center"><img src="Docs/screenshots/sample-layout.png" width="200"><br><sub>Layout, Safe Area & Theme</sub></td></tr>
</table>

## 빌드 & 실행

```bash
dotnet run --project IosApp1.Desktop              # 데스크톱에서 같은 AXAML 빠르게 확인
dotnet build IosApp1.iOS -f net10.0-ios           # iOS 시뮬레이터 빌드 (설치/실행 절차는 CLAUDE.md)
```

환경 구성: [Docs/ENV-SETUP.md](Docs/ENV-SETUP.md) · 라이선스 메모: [Docs/LICENSE-NOTES.md](Docs/LICENSE-NOTES.md)

## 라이선스

이 저장소는 제품이 아닌 **검증용 데모**입니다. 데모 코드는 출처 표시 없이 자유롭게 가져다 쓰셔도 됩니다
(MIT 조건과 동일하게 "있는 그대로(AS IS)" 제공되며, 사용에 따른 책임은 사용자에게 있습니다).

다만 이 데모가 의존하는 오픈소스의 저작권 표시는 **각 라이선스에 따라 유지해야 합니다.** 특히 앱을 배포할 때:

- **Avalonia** — MIT License, `Copyright (c) AvaloniaUI OÜ` ([LICENSE](https://github.com/AvaloniaUI/Avalonia/blob/main/licence.md))
  → 배포하는 앱의 오픈소스 고지(설정 > 정보 화면 등)에 저작권 표시와 MIT 라이선스 문구를 포함

## 서드파티

- Avalonia (MIT, © AvaloniaUI OÜ), CommunityToolkit.Mvvm (MIT, © .NET Foundation and Contributors)
- `IosApp1/Assets/A2ui/*.json`: A2UI basic catalog 예제 (Apache-2.0, [NOTICE](IosApp1/Assets/A2ui/NOTICE.md))
- 아이콘 경로: Material Icons (Apache-2.0)

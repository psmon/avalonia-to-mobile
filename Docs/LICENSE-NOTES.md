# 라이선스 점검 (2026-12-20)

> 법률 자문이 아닌 기술 검토 메모. 상용 출시 전 각 패키지의 실제 LICENSE 파일을 다시 확인할 것.

## 결론

Avalonia 코어(이 앱이 쓰는 UI 프레임워크)는 **MIT**. 상용 앱을 **무료**로 만들고 App Store에 판매·배포할 수 있으며,
**내 앱 소스를 공개할 의무가 없다** (MIT는 카피레프트가 아님).

## MIT 조건 요약

| 항목 | 내용 |
|---|---|
| 사용·수정·배포·판매 | 자유, 무료 |
| 내 소스 공개 의무 | **없음** (GPL과 달리 파생물 공개 요구 없음) |
| 유일한 의무 | 저작권 고지 + 라이선스 문구를 "소프트웨어의 사본 또는 상당 부분"에 포함 → 앱의 *오픈소스 라이선스 / 정보* 화면이나 번들 내 텍스트로 고지 |
| 보증·책임 | "AS IS" — 보증 없음, 문제 발생 시 책임은 사용자 본인 |

원문: <https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md> ("Copyright (c) AvaloniaUI OÜ", The MIT License)

## 주의 — 유료/별도 라이선스 영역

Avalonia 코어와 별개로 **상용 툴링/애드온**은 별도 라이선스:
- Avalonia 12와 함께 "Accelerate" 브랜드가 정리되고 **Community(비상용)** / **Avalonia Plus(상용)** 티어로 개편.
- 대상: 개발 도구(DevTools 등), 일부 프리미엄 컨트롤/애드온, Avalonia XPF(WPF 호환 레이어).
- **규칙: 이 저장소에서는 MIT 코어 패키지만 사용한다.** 유료 티어 패키지를 추가하기 전에는 사용자에게 먼저 확인.

### 템플릿이 넣은 `AvaloniaUI.DiagnosticsSupport` (확인 완료)

- Avalonia Developer Tools(별도 도구)와 앱을 연결하는 브리지. NuGet에 라이선스 표기 없음 → MIT 코어로 보지 않는다.
- `IosApp1.csproj`에서 **Debug 빌드에만 포함**, Release에서는 `IncludeAssets=None` / `PrivateAssets=All`로 제외되고
  `App.axaml.cs`의 `AttachDeveloperTools()`도 `#if DEBUG` 안에 있다 → **배포(Release) 앱에는 포함되지 않음**.
- 이 조건을 깨지 말 것. Release 산출물에 들어가게 바꾸려면 라이선스부터 다시 확인.

## 함께 들어가는 주요 의존성

| 패키지 | 라이선스 |
|---|---|
| Avalonia / Avalonia.iOS | MIT |
| SkiaSharp, HarfBuzzSharp (렌더링) | MIT (네이티브 Skia는 BSD-3) |
| .NET 런타임 / .NET for iOS | MIT |
| CommunityToolkit.Mvvm (사용 시) | MIT |

→ 모두 고지만 하면 되는 허용형 라이선스. 새 NuGet 추가 시 GPL/LGPL/비상용 조건이 없는지 확인한다.

## 출처
- [Avalonia licence.md](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)
- [Building a sustainable future for Avalonia](https://avaloniaui.net/blog/building-a-sustainable-future-for-avalonia)
- [Retiring Accelerate: One Brand, One Clear Path](https://avaloniaui.net/blog/retiring-accelerate)
- [Accelerate Licensing Changes – Discussion #19804](https://github.com/AvaloniaUI/Avalonia/discussions/19804)
- [Avalonia FAQ](https://avaloniaui.net/FAQ)

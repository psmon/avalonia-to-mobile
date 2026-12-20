# A2UI (Agent-to-User Interface) 조사 (2026-12-20)

플레이그라운드 **첫 번째 메뉴**에 "AI 응답을 UI로 렌더링" 컨셉을 넣기 위한 조사 메모.

## 한 줄 요약

AI 에이전트가 HTML/코드가 아닌 **선언형 JSON(데이터)**으로 UI를 기술해 보내면, 앱이 **자기 네이티브 컴포넌트**로
그리는 오픈 프로토콜. 구글이 2025-12 공개, 현재 **v1.0 (current)**, 라이선스 **Apache-2.0**.

- 저장소: <https://github.com/a2ui-project/a2ui> (구 `google/A2UI`에서 이전)
- 스펙: <https://a2ui.org/specification/v1.0-a2ui/> · 버전 상태: `specification/versions.json`
  (v1.0 current / v0.9.1·v0.9 previous / v0.8 deprecated)
- 체험: [A2UI Composer](https://a2ui-project.github.io/composer/) (JSON 시각 편집), [A2UI Theater](https://a2ui-composer.ag-ui.com/theater)

## 핵심 개념

| 개념 | 설명 |
|---|---|
| Surface | 에이전트가 그리는 UI 영역 하나 (`surfaceId`) |
| Catalog | 앱이 **허용한 컴포넌트 목록**. 에이전트는 카탈로그에 있는 것만 조합 가능 → 보안 경계 |
| Components | **평평한(flat) 리스트** + `id`/`children` 참조로 트리 구성 → 스트리밍·부분 갱신에 유리 |
| Data model | UI와 분리된 JSON 데이터. 컴포넌트는 `{"@path": "/x"}`로 바인딩 |
| Functions | 카탈로그가 정의한 순수 함수 (`formatDate`, `formatString`, `required`, `email` …) — `{"@call": ...}` |
| Action | 버튼 클릭/폼 제출 등 사용자 이벤트를 에이전트로 되돌려 보냄 (renderer → agent) |

## 메시지 (v1.0, agent → renderer)

`createSurface` · `updateComponents` · `updateDataModel` · `deleteSurface` · `callRendererFunction` · `agentFunctionResponse`
(모든 메시지에 `"version": "1.0"`. v0.8의 `surfaceUpdate/dataModelUpdate/beginRendering`은 구버전 이름)

```json
{ "version": "1.0", "createSurface": { "surfaceId": "s1",
    "catalogId": "https://a2ui.org/specification/v1_0/catalogs/basic/catalog.json" } }
{ "version": "1.0", "updateComponents": { "surfaceId": "s1", "components": [
    { "id": "root", "component": "Card", "child": "col" },
    { "id": "col", "component": "Column", "children": ["title", "go"] },
    { "id": "title", "component": "Text", "text": { "@path": "/flightNumber" } },
    { "id": "go", "component": "Button", "child": "go_label", "action": { ... } } ] } }
{ "version": "1.0", "updateDataModel": { "surfaceId": "s1", "path": "/", "value": { "flightNumber": "KE 017" } } }
```

## Basic 카탈로그 v1 (렌더러가 구현할 대상)

- 컴포넌트 18개: `Text` `Image` `Icon` `Video` `AudioPlayer` `Row` `Column` `List` `Card` `Tabs` `Modal` `Divider`
  `Button` `TextField` `CheckBox` `ChoicePicker` `Slider` `DateTimeInput`
- 함수: `required` `regex` `length` `numeric` `email` `formatString` `formatNumber` `formatCurrency` `formatDate`
  `pluralize` `openUrl` `and` `or` `not`
- 예제 JSON 다수: `catalogs/basic/v1/examples/` (flight-status, login-form, product-card, recipe-card, chat-message,
  coffee-order, music-player, credit-card …) → **오프라인 데모 데이터로 그대로 사용 가능** (Apache-2.0, 고지 필요)
- 구현 가이드: `catalogs/basic/v1/basic_catalog_implementation_guide.md`

## 렌더러 현황 — Avalonia는 없음

- 공식: Lit, Angular, React (TS) · Flutter (Dart) · SwiftUI · Jetpack Compose
- .NET 커뮤니티: `mo-esmp/blazor-a2ui` (Blazor/MAUI Blazor), `CodeSoupCafe/CodeSoupCafe.Maui` (MAUI, v1.0) — 모두 초기 단계
- **Avalonia 렌더러는 존재하지 않음 → 직접 작성 필요.** 구조가 단순해(평평한 컴포넌트 목록 + 데이터 바인딩)
  카탈로그 부분집합부터 단계적으로 구현 가능. Avalonia 렌더러 자체가 이 저장소의 차별 포인트가 될 수 있음.

## 아키텍처 (공식 3계층)

1. **Inference**: LLM이 A2UI 스킬(프롬프트/스키마) 기반으로 UI 기술 생성
2. **Transport**: Agent SDK(Python `a2ui-agent-sdk`, TS `@a2ui/agent`)가 검증 후 A2UI 메시지로 변환 →
   A2A / AG-UI / 임의 스트림(SSE·WebSocket)으로 전송
3. **Rendering**: Core(메시지 파싱·상태·데이터모델) + 프레임워크 어댑터 + 카탈로그 → **여기가 우리가 만들 부분**

## 이 앱에 도입하는 단계안

1. **오프라인 렌더러**: 번들한 공식 예제 JSON을 Avalonia 컨트롤로 렌더링 (네트워크·LLM 없음)
   - C# Core: 메시지 파서(System.Text.Json) → Surface 상태 / 컴포넌트 맵 / 데이터모델
   - Avalonia 어댑터: `Column→StackPanel`, `Row→StackPanel(H)/Grid`, `Card→Border.group`, `Text→TextBlock`(variant→스타일),
     `Button`, `TextField→TextBox`(TextInputOptions 매핑), `CheckBox`, `Slider`, `Divider`, `Image`, `List`
   - `@path` 양방향 바인딩, `formatString/formatDate` 등 함수 일부
   - Action은 화면 하단 로그로 표시
2. **스트리밍 시뮬레이션**: 메시지를 시간차로 흘려 점진 렌더링 확인
3. **실제 LLM 연결**: 서버(Python ADK 등) 또는 앱에서 직접 LLM 호출 → A2UI JSON 수신 → 렌더 → Action 회신

## 구현 현황 (2026-12-20) — 1단계 + 2단계(스트리밍 재생) 완료

- 지원: Text(마크다운 헤딩 `#`~`######`, 인라인 마커 제거), Image(URL 검증·비동기 로드·variant/fit), Icon(Material 경로 일부),
  Row/Column(flex justify·align·weight), List(세로=Column, 가로=스크롤), Card, Tabs, Divider, Button(@checks로 비활성·action
  송신), TextField(양방향·obscured/longText/number·@checks 에러), CheckBox, Slider, DateTimeInput(ISO 8601 왕복)
- 함수: formatString(`${/path}`, 상대경로, 중첩 호출), formatNumber/Currency/Date(TR35→.NET), pluralize, required,
  email, regex, length, numeric, and/or/not. 템플릿 children(`{"path","componentId"}`) 지원
- 미지원(자리표시 표시): Modal, ChoicePicker, Video, AudioPlayer, openUrl, callRendererFunction/agentFunctionResponse
- 시뮬레이터 확인: 8개 예제 렌더링 OK (flight-status, login-form, coffee-order, product-card, task-card, weather-current,
  recipe-card, music-player)
- 알려진 한계: Inter 폰트에 없는 이모지(⛅ 등)는 "?"로 표시 / task-card의 DatePicker·TimePicker가 좁은 Row에서 눌려 보임
- 다음: 3단계 실제 LLM 연결 (A2UI JSON 생성 → 스트림 수신 → action 회신)

## 출처

- [a2ui-project/a2ui (GitHub)](https://github.com/a2ui-project/a2ui) · [a2ui.org](https://a2ui.org)
- [v0.9 Evolution Guide](https://a2ui.org/specification/v0.9-evolution-guide/)
- [MarkTechPost — Google Introduces A2UI](https://www.marktechpost.com/2025/12/22/google-introduces-a2ui-agent-to-user-interface-an-open-sourc-protocol-for-agent-driven-interfaces/)
- [CopilotKit — A2UI v0.9: What's new](https://www.copilotkit.ai/blog/a2ui-whats-new-in-google-generative-ui-spec)
- [Mete Atamel — A2UI with ADK](https://atamel.dev/posts/2026/03-30_a2ui_with_adk/)
- [Google Codelabs — ADK and A2UI](https://codelabs.developers.google.com/next26/adk-a2ui)

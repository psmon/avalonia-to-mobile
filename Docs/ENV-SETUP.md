# iOS (Avalonia / .NET 10) 개발 환경 — 점검 기록 & 설치 절차

## 점검 결과 (2026-12-20)

| 항목 | 상태 | 비고 |
|---|---|---|
| macOS | ✅ 15.6.1, Apple Silicon (arm64) | |
| 디스크 | ✅ 586GB 여유 | |
| Xcode.app | ⏳ App Store에서 다운로드 중 | 설치 후 버전 확인 → 워크로드 짝 맞추기 |
| xcode-select | ⚠️ CommandLineTools | Xcode 설치 후 전환 필요 |
| .NET SDK | ⚠️ 9.0.305만 있음 | .NET 9는 EOL. **.NET 10 SDK 설치 필요** |
| .NET 워크로드 | ❌ 없음 | **`ios`** 설치 필요 |
| 서명 인증서 | ✅ Apple Distribution / Developer ID Application (개인 계정) | Apple Development는 Xcode가 생성 |
| IDE | ✅ Rider | |
| Java/JDK | ❌ 없음 | Android 타깃 할 때만 필요 |
| Homebrew / Node | ✅ 7.0.20 / v24.8.0 | |

당시 최신: .NET 11.0.101 (STS), 10.0.405 (LTS) · Avalonia.iOS 12.x (12.0.0 2026-04, 12.1.1 2026-07).

## 설치 절차

### 1. Xcode
```bash
sudo xcode-select -s /Applications/Xcode.app/Contents/Developer
sudo xcodebuild -license accept
xcodebuild -runFirstLaunch
xcodebuild -downloadPlatform iOS      # iOS 시뮬레이터 런타임
xcodebuild -version                   # ← 이 버전으로 워크로드 짝 확인
```
Xcode → Settings → Accounts 에서 개발자 계정 로그인.

### 2. .NET 10 SDK
<https://dotnet.microsoft.com/download/dotnet/10.0> 에서 macOS Arm64 .pkg 설치 후 `dotnet --list-sdks`.
설치 후 저장소 루트에 `global.json`으로 10.0.x 고정.

### 3. iOS 워크로드 + Avalonia 템플릿
```bash
sudo dotnet workload install ios
sudo dotnet workload update --version <Xcode에 맞는 워크로드 세트>   # 필요 시
dotnet workload list
dotnet new install Avalonia.Templates
```

### 4. 동작 확인
```bash
dotnet new avalonia.xplat -n <App>     # Shared + Desktop + iOS(+Android/Browser) 헤드
dotnet build <App>.iOS -t:Run -f net10.0-ios
```
불필요한 헤드(Android/Browser)는 솔루션에서 제외.

### 5. 실기기 / 배포 준비 (참고 — 이 저장소는 출시하지 않음)
- 아이폰: 설정 → 개인정보 보호 및 보안 → 개발자 모드 ON
- developer.apple.com: Bundle ID 등록 → Development / App Store 프로비저닝 프로파일
- 아이폰에 TestFlight 앱 설치 (베타 배포 시)

## 실제 설치 기록 (2026-12-20)

- Xcode 26.3 → .NET SDK **10.0.202** (공식 .pkg, SHA-512·Microsoft 공증 확인) → `dotnet workload install ios --version 10.0.202`
  → ios 26.2.10233. 최신 10.0.405는 Xcode 27용이라 제외.
- 관리자 권한 단계는 `osascript ... with administrator privileges`로 실행하면 맥에 암호 창이 떠서 승인 가능
  (Claude Code의 `!` 명령에서는 `sudo` 암호 입력 불가).

### 트러블슈팅 — 시뮬레이터 런타임

- 빌드 오류 `ibtool error : iOS 26.2 Platform Not Installed` / `IBAgent-iOS` 통신 오류 = iOS 시뮬레이터 런타임이 없거나 마운트 안 됨.
  `xcrun simctl list runtimes`에 iOS가 보여야 정상.
- ⚠️ `xcrun simctl runtime list`에 같은 빌드가 "Unusable - Duplicate of …"로 두 번 나와도 **`simctl runtime delete`로 지우지 말 것.**
  두 항목이 같은 에셋 파일을 가리키고 있어 정상 런타임까지 삭제된다 (실제로 겪음 → 재다운로드).
- 런타임이 Ready인데 목록에 안 보이면: Simulator 앱 실행, 또는 관리자 권한으로 `killall -9 com.apple.CoreSimulator.simdiskimaged` 후 재확인.

## 참고
- Avalonia iOS 가이드: <https://docs.avaloniaui.net/docs/guides/platforms/ios/>
- Avalonia 지원 플랫폼: <https://docs.avaloniaui.net/docs/supported-platforms>
- .NET for iOS 릴리스(Xcode 짝): <https://github.com/dotnet/macios/releases>

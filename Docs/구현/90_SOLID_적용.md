# 90. SOLID 적용

경로는 모두 `Assets/_Prototype/Scripts/` 기준이다. 단계별 설명은 [README](README.md)의 전체 흐름에서 찾는다. 이 문서는 원칙마다 코드의 어디에 어떻게 드러나는지와, 일부러 적용하지 않은 곳을 모아 둔다.

## 원칙별 적용

### 단일 책임 (SRP)

| 어디 | 어떻게 |
|---|---|
| `Composition/` | 객체를 만들고 잇는 일은 여기에만 있다. `GameComposition`(전체), `CallAssembly`(통화), `EventAssembly`(근무 중 이벤트), `AppCatalog`(앱). 다른 폴더는 자기 의존을 만들지 않는다 |
| `Call/` | 통화를 상태 기계(`CallController`), 공유 상태(`CallSession`), 걸기 전 차단(`DialGate`), 턴 판정(`TurnJudge`), 수법 판정(`SchemeTracker`), 연출(`CallScenes`), 첫마디 침묵(`FirstWordWatch`), 음성 연결(`VoiceLink`), 로그(`CallLogWriter`)로 나눈다 |
| `Rules/` | 판정 규칙은 상태가 없는 static 클래스나 작은 규칙 객체다. 날짜 표 `DayPlan`은 예외로, 데이터를 들고 `Unlocked` 이벤트를 내는 객체다(`IDayPlan`, `IRoster`, `IUnlocks` 구현). 통화 진행(`Call/`)과 하루 진행(`Day/`)은 "언제"를, 규칙은 "어떻게 판정하는지"를 맡는다 |
| `Day/` | 시계(`WorkClock`), 순위표(`Scoreboard`), 동료 실적(`CoworkerSim`), 위험도(`RiskMeter`), 대포통장(`MuleAccount`), 송금 창구(`TransferDesk`), 단서(`ClueBook`)가 각각 한 클래스다 |
| `Day/Close/` | 퇴근 절차의 순서(`DayCycle`)와 그 안의 조각(`CullScene`, `GameOverScreen`, `SceneReloader`, `DevKeys`)을 나눈다. 평가 규칙은 `Rules/DayEvaluation.cs`에 있다 |
| `Day/Events/`, `Day/Endings/` | 이벤트 하나, 엔딩 사전 연출 하나가 클래스 하나다. 돌리는 쪽(`EventDirector`, `Endings`)에는 공통 순서만 있다 |
| `Front/` | 화면 하나가 클래스 하나다(`TitleMenu`, `OpeningSequence`, `PauseMenu`, `SettingsPanel`). 일시정지 상태(`GamePause`)와 설정 반영(`SettingsApplier`)은 화면과 따로 있다 |
| `Win98/` | 셸 본체(`Win98Desktop`)는 조각을 겹치는 순서와 창 관리만 맡고, 조각(`DesktopIcons`, `Taskbar`, `StartMenu`, `BalloonTip`, `DesktopCursor`)이 각자 그린다 |
| `Session/` | 저장 파일 읽고 쓰기(`SaveFile`), 날 넘김(`DayRollover`), 회차 기록(`DayRecord`), 설정 값(`ProtoSettings`)을 나눈다 |
| `Editor/SceneBuild/` | 씬 생성 도구는 만드는 대상별로 한 파일이다(`RoomBuilder`, `CrtBuilder`, `KeyboardBuilder`, `MouseBuilder`, `PhoneBuilder`, `ClutterBuilder`) |

### 개방-폐쇄 (OCP)

기능을 더할 때 기존 클래스의 본문을 고치지 않고 클래스를 더한 뒤 조립 지점의 목록에 한 줄을 넣는다.

| 더하는 것 | 구현할 것 | 등록하는 곳 | 고치지 않는 것 | 문서 |
|---|---|---|---|---|
| 앱 | `ProtoApp` | `AppCatalog.CreateApps` | `Win98Desktop` | [05](05_앱.md) |
| 수법 규칙 | `ITurnRule`, `ISchemeHandler` | `CallAssembly.Compose` | `TurnRules`, `TurnJudge` | [06](06_통화.md) |
| 음성 모드 | `VoicePipeline` | `CallAssembly.Compose`(`VoicePipelineTable.Register`). `VoiceMode`의 값과 `AiSettings`(`MissingKeys`, `ModeLabel`, `DefaultMode`)도 같이 고친다 | `VoiceLink`, `CallController` | [07](07_음성.md) |
| 근무 중 이벤트 | `OfficeEvent` | `EventAssembly.Compose` | `EventDirector` | [09](09_근무_중_이벤트.md) |
| 엔딩 사전 연출 | `IEndingIntro` | `GameComposition.Compose`(`endings.Init`의 목록). 엔딩 하나를 통째로 더하면 `EndingId`의 상수, 데이터의 `endings`, 부르는 쪽(`IEndingTrigger.Trigger`)도 필요하다 | `Endings` | [11](11_엔딩.md) |
| 설정 줄 | (클래스 없음) | `SettingsPanel.BuildSettings`의 `rows` | 창 배치 코드 | [02](02_타이틀과_설정.md) |

### 리스코프 치환 (LSP)

| 어디 | 어떻게 |
|---|---|
| `ProtoApp` | 셸은 모든 앱을 같은 방법으로 다룬다(`Build`, `OnOpened`, `OnClosed`, `Tick`, `Dispose`). 앱의 구체 타입을 검사하는 가지가 셸에 없다. 차이는 `Listed`, `Work`, `Unlocked` 같은 속성으로 드러낸다 |
| `OfficeEvent` | `EventDirector`는 배열의 순서대로 `Begin`, `Tick`, `End`만 부른다. 이벤트마다 다른 조건(날짜, 정전 중)은 이벤트 안에 있다 |
| `VoicePipeline` | `VoiceLink`는 어느 모드인지 모르고 `Connect`, `Answer`, `PlayerAudio`, `PlayerText`, `Interrupt`, `Close`를 부른다 |
| `IDialogueModule` | 가짜 대화(`MockDialogue`)가 낸 대답과 음성 파이프라인이 낸 대답이 같은 `VictimReply`로 같은 `TurnJudge.Apply`를 지난다 |
| `IEndingIntro` | `Endings`는 id로 찾은 연출의 `Play`를 돌리고 `RestartsAtDayOne`만 읽는다. 엔딩 id로 갈라지는 가지가 `Endings`에 없다 |

### 인터페이스 분리 (ISP)

한 객체가 여러 역할을 하면 역할마다 인터페이스를 따로 두고, 쓰는 쪽은 필요한 역할만 받는다.

| 구현 | 나눈 역할 |
|---|---|
| `CallController` | `ICallStatus`(읽기만), `ICallLine`(걸고 말하고 끊기), `IVoiceLinkStatus`(음성 연결 상태), `IVoiceDevices`(마이크와 스피커), `IVoiceEvents`(파이프라인의 통지) |
| `Win98Desktop` | `IAppLauncher`(창 열기와 찾기), `IDesktopView`(무엇이 보이는지 읽기), `INotifier`(알림 풍선) |
| `DayPlan` | `IDayPlan`(오늘 설정), `IRoster`(오늘 명단), `IUnlocks`(앱이 열렸는지) |
| `BossScript` | `IBossFeed`(메시지 읽기와 구독), `IBossVoice`(메시지 내기) |
| `ProtoAudio` | `ISfxPlayer`(효과음), `IAmbience`(배경 소리) |
| `DeskView`, `LeaderboardTv`, `MonitorSwap`, `CoworkerSeats` | `IDeskCamera`, `ITvBoard`, `IMonitorSwap`, `ICoworkerSeats`. 3D 씬 객체가 다른 계층에 내주는 것만 담는다 |
| `FrontEnd` | `IFrontEndState`(화면이 가려져 있는지 두 값만) |
| `EvidenceApp`, `MailApp` | `IEvidenceCollector`, `IMailDrop`. 앱이 다른 쪽에 내주는 메서드 하나씩만 담는다 |

예: 순찰(`PatrolEvent`)은 `IDesktopView`만, 설정 화면(`SettingsPanel`)은 `IAppLauncher`만, 메신저 앱은 `INotifier`만 받는다. 셋 다 같은 `Win98Desktop`이다.

### 의존 역전 (DIP)

| 어디 | 어떻게 |
|---|---|
| 계층 | 위 계층(`Call/`, `Day/`, `Front/`, `Apps/`)은 아래 계층의 구체 클래스가 아니라 `Contracts/`, `Win98/Contracts/`, `World/Contracts/`의 인터페이스에 기댄다. 폴더별 방향은 [README](README.md)의 계층 표에 있다 |
| 주입 | 순수 C# 객체는 생성자로, `MonoBehaviour`는 `Init`이나 `Bind`로 의존을 받는다. 조립 지점이 붙인 컴포넌트는 `Init`, 씬에 놓인 객체는 `Bind`다. 씬에 놓인 것 가운데 `CallController`만 `Init`을 쓴다. DI 프레임워크는 없다 |
| 조립 지점 | 구체 타입을 아는 곳은 `Composition/`뿐이다. `ProtoGame.Awake`가 `GameComposition.Compose`를 부른다([01](01_부팅과_조립.md)) |
| 싱글턴 | 게임 코드(`Composition/`과 `Editor/` 밖)에는 `ProtoGame.I`처럼 씬 객체의 static `I`를 읽는 곳이 없다 |
| 셸과 앱 | 셸(`Win98/`)은 `IAppSource`로 앱 목록을 받는다. `Apps/`를 모른다 |
| 3D 씬 | `Day/`와 `Front/`는 시점, TV, 배경 소리, 동료 자리, 모니터 전환을 `World/Contracts/`의 인터페이스로 시킨다(남은 예외는 아래 표) |
| 효과음 | static 입구 `ProtoSfx`는 `ISfxPlayer` 한 칸을 본다. `ProtoAudio`를 이름으로 부르지 않는다 |

## 일부러 적용하지 않은 곳

| 무엇 | 왜 |
|---|---|
| 세션 상태 static: `DayRecord`, `Watch`, `VoiceDisguise`, `ScreenMode` | 씬을 다시 불러도, 저장 파일을 읽은 뒤에도 남아야 하는 값이라 어디선가 static이어야 한다. 값 저장소일 뿐 다른 객체를 부르지 않으므로 의존 방향을 흐리지 않는다 |
| static 이벤트 허브 `CallEvents` | 통화와 듣는 쪽을 이미 떼어 놓는 계약이고, 가진 상태가 구독자뿐이다. 씬 스크립트가 `OnEnable`에서 구독하는 시점을 지키려고 static으로 둔다 |
| 설정 static: `ProtoSettings`, `MicPrefs`, `AiSettings` | `PlayerPrefs`와 설정 파일을 감싼 값이다. 프로세스에 하나뿐이다 |
| 상태 없는 static 도구: `Win98`, `Win98Icons`, `MiniJson`, `Http`, `Claude`, `VoicePrompt`, `NameFix`, `Filler`, `Money`, `GameDate`, `Rules/`의 판정 함수 | 입력만으로 결과가 정해지는 함수다. 바꿔 끼울 구현이 없어 인터페이스를 두지 않는다 |
| 씬 객체의 static `I`(`ProtoGame`, `CallController`, `Win98Desktop`, `FrontEnd`, `DeskView`, `MonitorScreen`, `ProtoAudio`) | 자동 캡처와 음성 점검 도구(`Editor/`)가 읽는 창구다. 게임 코드는 읽지 않는다 |
| `GameContext` | 역할별 인터페이스를 모아 둔 등록부다. 서비스 로케이터처럼 아무 데서나 꺼내 쓰지 않도록 `Composition/`과 `Editor/`만 읽는다 |
| `OfficeEvent`와 `ProtoApp`의 빈 virtual 메서드 | 인터페이스로 잘게 쪼개지 않았다. 돌리는 쪽이 모든 메서드를 모든 구현에 부르고, 구현은 필요한 것만 override 하는 편이 구현마다 빈 메서드를 쓰게 하는 것보다 짧다 |
| `IVoiceEvents`(멤버 5개) | 더 쪼개지 않았다. 부르는 쪽(`VoicePipeline.Post`)도 받는 쪽(`CallController`)도 하나씩이고, 일부만 필요한 소비자가 없다 |
| `ClaudeElevenPipeline`의 안쪽 | 받아쓰기, AI 호출, 목소리 합성, 반응음이 한 클래스에 있다. 스트리밍 도중의 상태를 서로 물고 있고, 키와 네트워크 없이는 돌려 볼 수 없는 경로다 |
| `World/`의 구체 타입을 다른 계층이 쓰는 세 곳 | 정전(`BlackoutEvent`)이 씬의 `Light`와 `FluorescentFlicker`를 직접 찾아 끄고, 처분 연출(`CullScene`)이 쓰러지는 동료의 `CoworkerIdle`을 끄고, 타이틀(`TitleMenu`)이 `TitleScene`의 렌더 텍스처를 직접 쓴다. 한 연출에서만 쓰는 씬 조작이라 계약으로 올리지 않았다. `TitleScene`은 만드는 일만 대리자로 받는다 |
| `World/` 안의 구체 참조: `DeskView.Bind`와 `ProtoAudio.Bind`(`MonitorScreen`), `CoworkerSeats`(`ProtoAudio`), `TvGlow.Bind`(`LeaderboardTv`), `MonitorSwap`과 `MonitorUpgrade.Apply`(`MonitorScreen`, `DeskView`), `TitleScene.Create`(`MonitorScreen`, `DeskView`, `ProtoAudio`) | 같은 계층의 씬 객체끼리이고 직렬화 필드를 직접 읽는다 |
| `World/`가 쓰는 `Win98Desktop`: `MonitorScreen`의 직렬화 필드 `desktop`, `DeskView`와 `ProtoAudio`가 읽는 `Win98Desktop.Typing` | 계층 표가 허용하는 방향이다. 씬이 그 필드로 데스크톱을 잇는다 |
| `ListApp` | `PhoneApp`과 `BrowserApp`을 타입으로 연다. 번호와 검색어를 넣는 앱 전용 메서드를 부르기 때문이다. 앱끼리 타입을 아는 곳은 여기뿐이다 |
| 한 클래스 안의 static: `DayCycle.LostTonight`, `SmsApp`의 `massDay`, `DeskView.zoomLearned`, `MonitorUpgrade.Texture`, 글꼴(`Win98.Font`, `Win98.Bold`)·스프라이트·그림·소리·반응음·음성 설정 캐시 | 씬을 넘어 남는 값이다. 수명을 바꾸면 동작이 바뀐다. `massDay`는 저장 파일과 `DayRecord.Reset`에 들어 있지 않다([05](05_앱.md)) |
| `Editor/`의 검증 도구(`ProtoCapture`, `VoiceSmokeTest`) | 게임 전체를 구체 타입으로 다루는 도구다. 계층 규칙의 바깥에 둔다 |

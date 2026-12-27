# 달빛 항로에서 확인할 수 있는 직무 역량

[모카트리 게임잡 공고](https://www.gamejob.co.kr/Recruit/GI_Read/View?GI_No=287043)의 [업무](https://www.gamejob.co.kr/Recruit/GI_Read_Comt_Ifrm?gno=287043&v1=)와 [지원 요건](https://www.gamejob.co.kr/Recruit/GI_Read_GI_Comment_Ifrm?gno=287043&v1=) 순서에 맞춰 이번 프로젝트에서 한 일을 연결했다. 각 번호는 원문 안에서의 순서다. 게임과 그래픽은 이 사례를 위해 새로 만들었다.

**검토 순서**　[6쪽 포트폴리오](TidewayDice-Portfolio.pdf) → [실행본](https://github.com/ruddnjsdl012-blip/TidewayDice/releases/tag/v1.0.0) → [플레이 기록](QA/ui.csv) → [초안과 변경 결과](Lab/README.md)

지원자가 요청한 기획 과제를 Codex가 구현하고 검증했다. 표의 **구현**은 저장소에서 다시 확인할 수 있는 작업이다. **부분**은 산출물이 있어도 지원자 개인의 경험이나 사람의 평가가 더 필요한 항목이다. 채용 공고의 개인 신상 관련 조건은 이 표에서 평가하지 않는다.

## 1. 담당 업무

| 순번 | 달빛 항로에서 한 일 | 확인 자료 | 범위 |
|---:|---|---|---|
| 1 | 주사위 합계 예측과 항구 진행을 결합했다. 한 눈만 더 굴리는 안에서 특정 선택이 불가능해지는 이유를 계산했다. | [설계와 비교 대상](DESIGN.md) | 구현 |
| 2 | 칩의 증감, 세 항구, 두 항로, 장비 네 개와 기록 가산점을 분리해 조정했다. | [규칙 데이터](../Assets/Resources/Rules/voyage.json) · [수치 실험](Lab/README.md) | 구현 |
| 3 | 목표와 조타권은 고정하고 예측, 공개, 정산에 따라 중앙과 하단의 행동을 바꿨다. | [와이어프레임](WIREFRAME.md) · [베팅](Media/06-table.png) · [조타](Media/07-steer.png) | 구현 |
| 4 | 상태마다 허용할 입력과 지켜야 할 조건을 정의했다. 같은 결과의 중복 정산을 테스트했다. | [상태 명세](DESIGN.md) · [규칙 검사](../Assets/Tests/Editor/VoyageTests.cs) | 구현 |
| 5 | Codex와 Unity 6으로 일반 항해, 오늘의 항해, 일지까지 연결한 Windows 게임을 제작했다. | [시작 씬](../Assets/Scenes/Table.unity) · [진입 코드](../Assets/Game/Runtime/GameApp.cs) | 구현 |
| 6 | 내장 imagegen으로 배경과 앱 아이콘을, Sound로 음악과 효과음을 만들었다. 음량이 지나치게 낮은 벨 두 개를 제외했다. | [채택 기준과 프롬프트](ASSETS.md) · [임포트 설정](../Assets/Editor/ImportArt.cs) | 구현 |
| 7 | 작업 지침과 진행 문서를 나눴다. Unity MCP 조회 도구를 세 개로 제한했다. | [지침](../AGENTS.md) · [프로젝트 스킬](../.agents/skills/tideway-check/SKILL.md) · [도구 응답](QA/mcp.json) | 구현 |
| 8 | 실제 실행본에서 두 화면비의 조작과 승패를 확인하고 자동 정책의 완주율을 비교했다. 외부 참가자의 재미와 조작 이해도는 아직 측정하지 않았다. | [실행 검사](QA/verified.json) · [사용자 테스트 설계](PLAYTEST.md) | 부분 |
| 9 | 에디터에서만 사라진 버튼을 재현했다. 렌더러 의존성을 명시하고 누락 검사를 넣었다. | [전](QA/editor-before.png) · [후](QA/editor-after.png) · [수정](https://github.com/ruddnjsdl012-blip/TidewayDice/commit/6e83ed9) | 구현 |
| 10 | Unity CLI의 입력 명령과 MCP 도구 목록을 확인했다. 명령 성공 후 화면이 그대로인 경우를 찾아 가상 장치로 다시 검사했다. | [시행착오](WORKFLOW.md) · [실제 화면 전이](QA/editor-input.json) | 구현 |

## 2. AI 에이전트와 언어 모델

| 순번 | 확인할 수 있는 판단과 동작 | 근거 | 범위 |
|---:|---|---|---|
| 1 | 긴 로그에서 대상 상태와 오류만 추려 전달했다. 모델이 예상한 동작을 JSON 값, 전수 검사, 캡처로 확인했다. | [작업 예시](WORKFLOW.md) · [검증 프로그램](../Tools/verify.mjs) | 구현 |
| 2 | 결정 이유와 다음 세션의 시작점을 분리했다. 규칙 변경 전후의 데이터를 보존했다. | [인계](STATE.md) · [초안](Lab/v1/rules.json) · [현재](../Assets/Resources/Rules/voyage.json) | 구현 |
| 3 | 지침, 상태 문서, 조회 권한, 프로젝트 경로, 실행 절차, 실패 조건을 하나의 반복 검사로 연결했다. | [프로젝트 지침](../AGENTS.md) · [MCP 연결 코드](../Tools/probe-unity.mjs) · [검증 절차](../.agents/skills/tideway-check/SKILL.md) | 구현 |
| 4 | 코드 작성은 Codex, 그림은 imagegen, 소리는 Sound를 선택했다. 그림에서 오판할 수 있는 주사위 눈은 런타임 메시가 표시한다. | [생성 기록](ASSETS.md) · [입체 주사위](../Assets/Game/Runtime/DiceStage.cs) | 구현 |
| 5 | 배포 빌드 성공 뒤 에디터와 실제 플레이어의 차이를 다시 추적했다. | [재현과 조치](WORKFLOW.md) · [입력 기록](QA/editor-input.json) | 구현 |

## 3. 개발 도구와 환경

| 순번 | 확인할 수 있는 작업 | 근거 | 범위 |
|---:|---|---|---|
| 1 | 이번 제작에서 코딩, 이미지, 음악과 효과음 생성 도구를 함께 사용했다. 개인의 평소 사용 빈도와 다른 제품의 숙련도는 판단할 수 없다. | [작업 흐름](WORKFLOW.md) · [리소스](ASSETS.md) | 부분 |
| 2 | 경로를 고정하고 .NET, Node.js, Unity 배치 모드, FFmpeg를 실행했다. 로그와 종료 코드를 검사한다. | [빌드 도구](../Tools/verify.mjs) · [시연 영상 도구](../Tools/render-tour.mjs) | 구현 |
| 3 | 재개할 때 읽을 문서와 테스트 절차를 지정했다. MCP에서 허용 목록 밖 도구가 발견되면 중단한다. | [인계](STATE.md) · [로컬 스킬](../.agents/skills/tideway-check/SKILL.md) · [MCP](../Tools/probe-unity.mjs) | 구현 |
| 4 | 공개 눈이 3인 예측에서 조타와 재개를 요구사항부터 실제 클릭까지 추적했다. | [명세](DESIGN.md) · [실행 코드](../Assets/Game/Runtime/GameApp.Validation.cs) · [입력 이력](QA/ui.csv) | 구현 |

## 4. 기획과 제작

| 순번 | 확인할 수 있는 작업 | 근거 | 범위 |
|---:|---|---|---|
| 1 | 한 판의 손익, 한 항구의 조타권 관리, 전체 항해의 장비와 완주 기록에 서로 다른 목표를 부여했다. | [설계](DESIGN.md) · [항해 상태](../Assets/Game/Core/Voyage.cs) | 구현 |
| 2 | ‘한 칸만 살릴 수 있다’를 구간, 경우의 수, 보정 방향, 정산 버튼과 예외로 나눴다. | [확률과 보정](../Assets/Game/Core/TableRules.cs) · [화면 구현](../Assets/Game/Runtime/GameApp.Table.cs) | 구현 |
| 3 | 엔진 독립 규칙을 먼저 확정하고 같은 파일을 실험과 Unity가 읽도록 했다. 이후 그래픽과 저장을 연결했다. | [실험 프로젝트](../Tools/Lab/Lab.csproj) · [런타임 의존성](../Assets/Game/Runtime/Tideway.Runtime.asmdef) | 구현 |
| 4 | 규칙, 아트, 사운드, UI와 QA가 서로 넘겨줄 자료와 검수 기준을 정의했다. 여러 사람이 주고받은 결과물은 없다. | [제작 순서](DESIGN.md) · [인수 기준](WORKFLOW.md) | 부분 |
| 5 | 항해와 성장, 실패와 재시작이 가능한 프로토타입을 완성하고 자동 조작으로 개선했다. 직접 플레이한 사람의 평가 자료는 없다. | [48초 영상](https://raw.githubusercontent.com/ruddnjsdl012-blip/TidewayDice/main/Docs/Media/TidewayDice.mp4) · [실행 결과](QA/verified.json) | 부분 |
| 6 | 등대 고정 선택과 외항의 과도한 우세를 찾아 목표와 지급량을 변경한 뒤 동일 표본에서 비교했다. | [전후 결과](Lab/README.md) · [조정 커밋](https://github.com/ruddnjsdl012-blip/TidewayDice/commit/06be592) | 구현 |
| 7 | 설계, 구현, 실행 검증, 수정, 배포의 이력을 남겼다. 지원자 본인의 주도 방식과 판단은 면접에서 별도 설명이 필요하다. | [변경 이력](https://github.com/ruddnjsdl012-blip/TidewayDice/commits/main/) · [배포본](https://github.com/ruddnjsdl012-blip/TidewayDice/releases/tag/v1.0.0) | 부분 |

## 5. 기술 우대 항목

| 순번 | 확인할 수 있는 작업 | 근거 | 범위 |
|---:|---|---|---|
| 1 | Codex로 프로젝트 단위의 코드를 작성하고 엔진 독립 규칙과 Unity 런타임의 어셈블리를 분리했다. | [Core](../Assets/Game/Core/Tideway.Core.asmdef) · [Runtime](../Assets/Game/Runtime/Tideway.Runtime.asmdef) | 구현 |
| 2 | 반복 실험, EditMode, 빌드, 포인터 입력, CSV 대조 실패를 한 명령에서 확인한다. | [자동 검사](../Tools/verify.mjs) | 구현 |
| 3 | Unity 6000.3.22f1의 씬과 Windows x64 실행본을 만들었다. | [버전](../ProjectSettings/ProjectVersion.txt) · [빌드 진입점](../Assets/Editor/PlayerBuild.cs) | 구현 |
| 4 | 저장과 복원 코드를 따라가며 한 건의 손상이 다른 일지 열람을 막는 문제를 격리했다. | [일지](../Assets/Game/Runtime/PlayerJournal.cs) · [복구 테스트](../Assets/Tests/Editor/JournalTests.cs) | 구현 |
| 5 | main과 feat/voyage를 나누고 기능, 수정, 테스트를 별도 커밋으로 관리했다. 동료 리뷰와 다인 협업 실적은 없다. | [브랜치](https://github.com/ruddnjsdl012-blip/TidewayDice/branches) · [이력](https://github.com/ruddnjsdl012-blip/TidewayDice/commits/main/) | 부분 |
| 6 | 216개 조합과 공개 눈별 기본 적중, 조타 기회를 계산했다. 정책별 2만 회 항해를 반복했다. | [경우의 수](Lab/v2/odds.csv) · [자동 정책 결과](Lab/v2/simulation.csv) | 구현 |
| 7 | 다음 행동과 위험 정보를 분리한 화면을 설계하고 서로 다른 화면비에서 글자와 클릭을 검사했다. | [와이어프레임](WIREFRAME.md) · [화면 검사](../Assets/Game/Runtime/GameApp.Validation.cs) | 구현 |
| 8 | 선택형 난이도 응답과 로컬 CSV 집계까지 검증했다. 외부 참가자의 응답을 반영한 변경은 아직 없다. | [진행안](PLAYTEST.md) · [분석기](../Tools/feedback.mjs) · [자동 표본](QA/feedback.json) | 부분 |
| 9 | 생성한 그림의 구도와 UI 대비, 음악과 효과음의 길이, 피크와 재생 시점을 확인했다. | [리소스 선정](ASSETS.md) · [음향 구현](../Assets/Game/Runtime/SalonAudio.cs) · [시연 큐](QA/cues.csv) | 구현 |
| 10 | 독립 게임 프로젝트를 기획부터 공개 가능한 플레이어까지 완성하고 검증에 따라 개선했다. | [첫 화면](Media/01-title.png) · [완주](Media/12-arrival.png) · [공개 릴리스](https://github.com/ruddnjsdl012-blip/TidewayDice/releases/tag/v1.0.0) | 구현 |

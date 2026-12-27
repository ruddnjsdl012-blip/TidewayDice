# AI를 사용한 제작과 검증

이 프로젝트의 의뢰는 채용 과제에 맞춘 독립 게임 제작과 공개 배포였다. Codex가 항해와 주사위를 결합한 규칙을 제안하고 C# 구현, 자동 입력, 수치 비교, 문서와 배포 도구를 작성했다. 배경과 아이콘에는 내장 imagegen, 연주곡과 효과음에는 Sound를 사용했다. 플레이 중 생성 모델이나 외부 API에 연결할 필요가 없다.

## 첫 판 하나로 보는 검증 흐름

다음은 실제 동작에서 추린 작업 명세 예시다. 작업 대화나 모델의 비공개 기록을 옮긴 내용은 없다.

```text
현재 상태    규칙 2, 일반 항해 287054, 월광 부두 내항, 60칩
입력         빨간 눈 3에서 등대 선택 → 20칩 → 굴리기
기대         흰 눈 6과 3, 합 12, 정산 전 잔액 60
제약         저장 후 다음 난수로 넘어가면 안 된다. 조타는 한 번만 허용한다.
재개 절차    메뉴 → 출항 화면 → 새 항해 취소 → 이어서 항해
완료 기준    같은 합계에서 조타 -1 → 100칩 → 장비 선택. 재정산 요청 거절
증거         단계별 화면, 입력과 잔액 CSV, 명령 재생 테스트
```

[베팅](Media/06-table.png) → [결과 공개](Media/07-steer.png) → [장비](Media/10-outfit.png). [포인터 입력 기록](QA/ui.csv)은 각 클릭의 직전·직후 상태를 담는다. [일지](QA/simulated-turns.csv)는 정산된 판만 담는다. 첫 번째 기록은 항해 번호 287054가 있는 행에서 확인할 수 있다. 재개 후 같은 합이 나와도 손익이 두 번 반영되면 실패다.

## 긴 작업의 맥락과 도구

모델이 한 번에 참고할 수 있는 토큰 수에는 한계가 있고, 긴 로그에는 같은 문자열이 반복된다. 재개할 때는 [지침](../AGENTS.md), [인계 문서](STATE.md), 현재 브랜치, 변경 파일을 먼저 확인한다. 규칙 변경이면 JSON과 규칙 테스트를, 버튼 문제면 해당 뷰와 재현 화면을 읽는다. 실패한 실행의 원본은 로컬에 보존하고 공개 자료에는 경로나 계정 값이 없는 요약을 넣었다.

| 단계 | 선택한 도구 | 확인 후 다음 단계로 넘기는 것 |
|---|---|---|
| 기획 | Codex, Markdown | 입력·상태·예외·완료 기준이 있는 [명세](DESIGN.md)와 [화면 흐름](WIREFRAME.md) |
| 프로그래밍 | C#, .NET 10, Unity 6 | Unity가 없어도 검사 가능한 규칙과 두 실행 환경이 함께 쓰는 [데이터](../Assets/Resources/Rules/voyage.json) |
| 그래픽 | imagegen, uGUI, 메시와 셰이더 | 제목 여백과 대비가 있는 배경, 결과 데이터에 맞춰 정지하는 3D 주사위 |
| 음향 | Sound, PCM, Unity AudioSource | 피크와 앞뒤 여백을 검사한 효과음, 반복 가능한 배경 연주, 각각의 음소거 |
| 연동 | Unity CLI 1.4.0, MCP | 경로와 씬 확인 후 읽기 전용으로 노출된 세 도구의 [응답](QA/mcp.json) |
| QA·배포 | NUnit, Node.js, .NET | 2개 화면비에서 같은 상태 전이를 재현한 플레이어와 압축 해제 검사 |

아트 작업의 요청 조건은 비어 있어야 하는 영역과 시선 방향까지 지정했다. 배경에 고정된 글자나 눈을 넣으면 합계와 어긋날 수 있어 중요한 정보는 게임이 그린다. 벨 두 개는 각각 최대 진폭이 16비트 기준 6과 14여서 버렸다. [원화와 오디오 기준](ASSETS.md)에서 원본 요청을 볼 수 있다.

### 연결 권한과 실행 환경

- [프로젝트 스킬](../.agents/skills/tideway-check/SKILL.md)이 규칙, MCP 조회, 실제 빌드 검사의 순서와 정지 조건을 정의한다. 검사는 저장소에 포함된 프로그램이 수행한다.
- [MCP 조회 프로그램](../Tools/probe-unity.mjs)은 Unity CLI의 표준 입출력 서버에 현재 프로젝트를 지정한다. 초기화 → 도구 목록 대조 → 에디터·씬·콘솔 조회 → 연결 종료 순서다. 에디터 조작과 테스트 입력은 별도의 Unity CLI 명령에서 수행했다.
- 도구 응답이 성공이어도 경로, 열린 씬, 게임 상태가 기대와 다르면 원인을 먼저 조사한다. 예를 들어 빈 씬이 열렸을 때 검사가 중단됐고 Table 씬을 연 뒤 다시 통과했다.
- 일반 세이브와 테스트 계정을 구분한다. 검사용 실행 인자는 로컬 일지를 읽거나 덮어쓰지 않는다. 원본 로그, 개인 CSV, 내려받기 인증 정보, 생성 세션 자료는 Git에서 제외한다.

## 실제로 바뀐 네 가지

### 1. 고정 선택으로 더 쉽게 완주했다

초안에서 등대만 고르면 60.510%, 조건부로 고르면 58.735%가 완주했다. 두 경계에서 조타를 쓸 수 있는 등대의 순이익을 낮췄다. 동시에 항구 목표와 외항의 추가 보상을 조정했다. [재실험](Lab/README.md)에서 조건부 선택 52.305%, 등대 고정 32.765%였다. 여러 변수가 함께 바뀌었으므로 [다른 표본에서 한 항목씩 되돌리는 실험](Lab/comparison.csv)을 추가했다.

### 2. 에디터에서 버튼 배경과 아이콘이 사라졌다

| Windows 실행본과 비교하며 찾은 문제 | 수정 후 같은 에디터 첫 화면 |
|---|---|
| ![렌더러 누락으로 글자만 보이는 첫 화면](QA/editor-before.png) | ![버튼 배경과 아이콘이 복원된 첫 화면](QA/editor-after.png) |

에디터에서 장식 오브젝트의 그리기 순서를 조회할 때 CanvasRenderer가 없다는 예외가 발생했다. [Deco](../Assets/Game/Runtime/Deco.cs)와 [Emblem](../Assets/Game/Runtime/Emblem.cs)에 필수 컴포넌트를 지정했다. [화면 검사](../Assets/Game/Runtime/GameApp.Validation.cs)에는 모든 Graphic의 렌더러 존재 여부를 추가했다. 수정 후 첫 화면의 49개, 규칙 화면의 82개 모두 누락이 없었다.

숨긴 Windows 창의 캡처가 검은색이던 문제도 별도로 있었다. 카메라가 캔버스를 그린 다음 RenderTexture에서 픽셀을 읽고, 버튼 중심을 같은 카메라의 화면 좌표로 변환했다. 캡처마다 밝은 픽셀 수, 글자 누락, 텍스트 크기를 확인한다. 레이캐스트 결과에서 기대한 버튼이 맨 앞에 있어야 한다.

### 3. 명령의 성공과 화면 전이가 달랐다

Unity CLI의 키 입력 명령이 성공을 반환했지만 F1 입력 뒤에도 화면이 Home이었고 키 상태도 꺼져 있었다. 해당 실행은 통과로 세지 않았다. 같은 에디터에서 Input System에 임시 Keyboard와 Mouse를 등록해 누름과 뗌을 별도 이벤트로 보냈다. 매 단계에서 현재 뷰와 렌더러 수를 다시 조회한 후 가상 장치를 제거했다. [전이 기록](QA/editor-input.json)은 Home → Rules → Home → Rules → Home이다. 운영체제의 물리 키보드나 마우스 사용성은 별도 확인이 필요하다.

### 4. 하나의 손상된 기록이 다른 항해까지 막았다

초기 로더는 진행 중인 항해만 복원해 검사했다. 완료 일지에 잘못된 명령이 있으면 상세 조회와 CSV 내보내기 도중 예외가 날 수 있었다. [일지 로더](../Assets/Game/Runtime/PlayerJournal.cs)는 최근 12개를 개별 재생한다. 복원할 수 없는 행은 제외하고 유효한 행동 기록의 요약 값은 다시 계산한다. [저장 테스트](../Assets/Tests/Editor/JournalTests.cs)는 잘못된 명령, 잘못된 잔액, 중복 정산, 끊긴 JSON과 버전 불일치를 검사한다.

## 같은 환경에서 재현하기

Windows x64, Unity 6000.3.22f1과 Windows Build Support, Node.js 20 이상, .NET 10 SDK가 필요하다. Unity 에디터 경로가 기본 설치 위치와 다르면 환경 변수 `UNITY_EDITOR`에 Unity.exe 경로를 지정한다. Node.js 도구는 표준 라이브러리만 사용한다.

```powershell
# 프로젝트를 열고 Assets/Scenes/Table.unity를 연 상태
node Tools/probe-unity.mjs

# 에디터를 닫은 복사본에서 실행
unity projects verify . --json
node Tools/verify.mjs --player
dotnet run --project Tools/Pack -c Release
```

[검증 프로그램](../Tools/verify.mjs)은 실패 시 0이 아닌 종료 코드를 반환하고 실행마다 `LocalOnly/verify-*`에 원본을 만든다. [패키징 도구](../Tools/Pack/Program.cs)는 두 프로젝트 DLL의 디버그 심볼 위치에 로컬 사용자 경로가 남지 않도록 배포 사본에 파일명만 기록한다. 원본 빌드는 그대로 둔다. ZIP을 새 폴더에 풀고 파일별 해시를 대조한 후 같은 조작과 CSV를 검사한다. 이미 동일한 이름의 ZIP이 있으면 덮어쓰지 않는다.

[원본 프로젝트 결과](QA/verified.json)와 [새로 복제한 프로젝트 결과](QA/clean-checkout.json)를 비교할 수 있다. 새 복제본은 게임 코드와 테스트가 확정된 [82a3ba9](https://github.com/ruddnjsdl012-blip/TidewayDice/commit/82a3ba9)에서 검증했다.

### 영상과 PDF 만들기

시연 영상은 실제 플레이어에서 고정 시드로 명령을 보내고 24fps로 시간과 포인터를 재생해 촬영했다. [동작 큐](QA/cues.csv)를 바탕으로 원래 게임 음원을 섞었다. 임의의 사용자가 직접 조작한 영상으로 해석하지 않는다. FFmpeg를 PATH에 등록하거나 `FFMPEG`로 경로를 지정하고 빈 작업 폴더에서 시작한다.

```powershell
Start-Process -FilePath .\Builds\Windows\TidewayDice.exe -Wait -WindowStyle Hidden -ArgumentList '-tidewayQA -recordTour -force-d3d11 -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile tour.log'
node Tools/render-tour.mjs LocalOnly/PlayerQA LocalOnly/demo.mp4
```

PDF는 Python 3.13과 reportlab 4.4.10에서 `python Tools/portfolio.py`로 다시 만들 수 있다. [생성 코드](../Tools/portfolio.py)가 저장소에 있는 한글 글꼴, 그림, 검사 요약과 시뮬레이션 표를 읽는다.

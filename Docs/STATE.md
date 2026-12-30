# 작업 인계

## v1.2.0 (2026-12-30)

- [승부 항해](SHOWDOWN.md)와 [실제 선택 화면](Media/18-fork.png)을 추가했다. 일반 전략 172,439판 중 145,638판은 결과를 확인할 때 조타할 수 없었다. 마지막 눈 앞에서만 전환·더블을 제안하고, 조타할 수 없는 승부 결과를 자동 정산한다. 자동 정산 중 메뉴를 열면 보류한다. 타이머로 다음 베팅을 시작하지 않는다.
- 기존 규칙 버전 2와 시드를 유지한다. 일반 모드는 기존 저장과 18열 CSV를 유지하고 승부 기록이 있는 일지는 22열이다. 그림과 오디오는 기존 리소스를 재사용했다. 마지막 눈만 따로 구르고 착지하도록 했고 정산 소리가 중복되지 않도록 했다. 연출과 판정 난수는 독립적이다.
- `dotnet run --project Tools/Lab -c Release -- --showdown Docs/Lab/showdown.csv`로 [세 전략 각 2만 항해](Lab/showdown.csv)를 대조했다. 유지 52.305%, 상황별 선택 56.480%, 더블 우선 34.805%. 각각 첫 1,024항해는 명령마다 복원을 검사한다. 이 실험은 플레이어의 재미를 측정하지 않는다.
- `node Tools/verify.mjs --player`로 기존 6개 전략 12만 항해, 115,816개 조건과 216개 눈 조합을 재검사했다. 일반 항해 데이터 3종과 대조해 일치했다. Node 일지 테스트 7개, Unity EditMode 34개 통과. Windows 1600×900, 1280×960 각각 입력 196회와 21개 화면에서 오류·레이아웃 경고 0건. [결과 요약](QA/verified-v1.2.json).
- [웹 빌드](WEB.md)와 Windows 빌드 모두 오류·경고 0건. `node Tools/web-package.mjs` 후 `node Tools/verify-showdown.mjs --viewport=1280x960`에서 승부 3가지 잔액, 선택 전 굴리기 차단, 실제 항해의 중간 복구와 종료를 확인했다. `node Tools/verify-showdown.mjs --offline --touch`에서 844×390 터치 모의 입력도 확인했다. `node Tools/verify-web.mjs --offline`에서 기본 연습 10판 235칩, `node Tools/verify-restart.mjs`에서 3회 재시작과 중복 정산 방지를 확인했다. 결과는 실행별 LocalOnly 하위 폴더에 남긴다.
- 기존 공개 Windows ZIP과 시연 영상은 초판이다. 승부는 웹용으로 공개한다. 실제 휴대전화와 사람 대상 사용성은 미검증이다. 특히 중간 선택 빈도와 전환 자원 설명을 관찰할 필요가 있다.

## v1.1.0 (2026-12-28)

- 웹 버전을 `gh-pages` 브랜치로 공개했다. 주소는 https://ruddnjsdl012-blip.github.io/TidewayDice/ 이다. 다시 올릴 때는 웹 빌드, `node Tools/web-package.mjs`, 브라우저 검사 순서로 확인한 뒤 `Builds/Web`을 올린다.
- 규칙 값과 규칙 버전은 그대로다. 구간 카드에 조타권을 쓴 확률을 막대와 숫자로 넣고, 판돈과 조타 선택 옆에 결과별 보유 칩과 목표 달성 여부를 넣었다.
- [정확한 확률 계산](Lab/exact.md)에서 조타권을 아끼는 선택이 거의 의미 없다는 것을 확인해 소개 문장을 고쳤다. 규칙을 바꾸려면 이 문서의 후보 비교부터 본다.
- Windows 배포본은 아직 v1.0.0이다.

## 웹 검증

- 브라우저 변경은 `feat/web-play`에서 관리한다. 공개 Windows v1.0.0과 분리해 만들었고 v1.1.0에서 main에 합쳤다.
- [브라우저판 사용법](WEB.md)에 일반 저장과 분리한 연습 항해, WebAssembly 빌드, 오프라인 검증 절차를 기록했다.
- 웹 전용 연결부는 `GameApp.Browser.cs`와 `Assets/Plugins/WebGL/Tideway.jslib`다. 공통 일지 코드의 CSV 생성은 `BuildCsv` 한 곳에서 처리한다.
- 로컬 브랜치의 EditMode 테스트 23개 중 2개는 연습 일지 격리와 CSV 내용 검증에 추가했다. 아래 공개판 테스트 이력은 v1.0.0 기준으로 유지한다.
- [로컬 검사 결과](QA/Web/README.md)에 Chrome과 Edge 오프라인 완주, 브라우저 재실행 3회, 터치 모의 검사, Git 소스의 새 빌드 비교를 기록했다. 새 웹 빌드의 압축을 풀면 게임 데이터에서 Unity의 빌드 식별자만 다르다.

## v1.0.0 기준선

- Unity 6000.3.22f1, Windows x64, 한국어, 가상 칩 전용. [Table](../Assets/Scenes/Table.unity)에서 시작한다. 최초 프로젝트와 분리한 저장소에서 `feat/voyage`로 작업했다.
- 규칙 버전 2. [설계](DESIGN.md)와 [항해 JSON](../Assets/Resources/Rules/voyage.json)을 함께 본다. 필수 저장 시점은 항로 확정, 굴림 확정, 정산, 장비 선택이다. 연출 중 종료해도 이미 뽑은 눈은 바뀌지 않는다.
- [밸런스](Lab/README.md)는 초안과 조정 후에 각 12만 회, 별도 표본에서 42만 회 자동 비교했다. 조건부 내항이 등대 고정에 앞선다. 규칙을 바꾸면 기존 로그의 재생 호환성과 버전 변경 필요성을 먼저 검토한다.
- [실행 검사](QA/verified.json)와 [새 복제본](QA/clean-checkout.json)이 일치한다. EditMode 21개, 집계기 4개, 두 해상도에서 166번씩 클릭했다. [압축 해제 후](QA/unpacked.json)에도 동일한 세 항해가 재현됐다.
- 에디터의 버튼 누락을 막으려면 사용자 정의 Graphic의 CanvasRenderer 의존성을 유지한다. [수정 경위와 재현 명령](WORKFLOW.md)에 에디터와 빌드를 분리해 검사하는 이유가 있다.
- 공개 자료에는 자동 입력만 포함한다. 외부 플레이어 모집과 인터뷰를 진행하지 않았다. [관찰 설계](PLAYTEST.md)에서 시작해 공개 눈 이해와 조타 발견을 확인한다. 원본 일지와 개인 메모는 로컬에만 둔다.

## 이어서 작업할 때

`git status -sb`와 프로젝트 경로를 확인한다. 작업 대상이 규칙이면 `Tools/Lab`, 화면이면 해당 `GameApp` 부분 클래스와 [와이어프레임](WIREFRAME.md), 저장이면 [일지 테스트](../Assets/Tests/Editor/JournalTests.cs)부터 읽는다. [검증 스킬](../.agents/skills/tideway-check/SKILL.md)에 따라 기존 결과와 대조하고, 기기별 원본 로그 대신 검증 요약을 갱신한다.
